using System.IdentityModel.Tokens.Jwt;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;
using PharmaFlow.Api.Middleware;
using PharmaFlow.Api.Services;
using PharmaFlow.Api.Data;
using PharmaFlow.Api.Repositories;
using PharmaFlow.Api.DomainServices;

var builder = WebApplication.CreateBuilder(args);
var connectionString =
    Environment.GetEnvironmentVariable("PHARMAFLOW_CONNECTION_STRING")
    ?? builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<NpgsqlDataSource>()));

builder.Services.AddScoped<AvailabilitySlotRepository>();
builder.Services.AddScoped<BookingRepository>();
builder.Services.AddScoped<EquipmentRepository>();
builder.Services.AddScoped<LaboratoryRepository>();
builder.Services.AddScoped<RatingRepository>();
builder.Services.AddScoped<RegistrationRepository>();
builder.Services.AddScoped<RegistrationStatusRepository>();
builder.Services.AddScoped<ReportRepository>();
builder.Services.AddScoped<ServiceRepository>();
builder.Services.AddScoped<UserRepository>();

builder.Services.AddScoped<AdminSeedService>();
builder.Services.AddScoped<AdminVerificationService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<EquipmentService>();
builder.Services.AddScoped<LaboratoryRegistrationService>();
builder.Services.AddScoped<LaboratoryService>();
builder.Services.AddScoped<RatingService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<TestingService>();
builder.Services.AddScoped<WorkflowService>();

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IUploadStorage, LocalUploadStorage>();
builder.Services.AddScoped<IAuthApiService, AuthApiService>();
builder.Services.AddScoped<IRegistrationApiService, RegistrationApiService>();
builder.Services.AddScoped<IAdminApiService, AdminApiService>();
builder.Services.AddScoped<ICatalogApiService, CatalogApiService>();
builder.Services.AddScoped<IBookingApiService, BookingApiService>();
builder.Services.AddScoped<IReportApiService, ReportApiService>();
builder.Services.AddScoped<IRatingApiService, RatingApiService>();
builder.Services.AddScoped<IPaymentApiService, PaymentApiService>();

var signingKey = builder.Configuration["Jwt:SigningKey"]
    ?? Environment.GetEnvironmentVariable("PHARMAFLOW_JWT_SIGNING_KEY");
if (string.IsNullOrWhiteSpace(signingKey))
{
    if (!builder.Environment.IsDevelopment())
        throw new InvalidOperationException("PHARMAFLOW_JWT_SIGNING_KEY must be configured outside Development.");

    signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    Console.Error.WriteLine("Using an ephemeral JWT key for this Development process.");
}

var signingKeyBytes = Encoding.UTF8.GetBytes(signingKey);
if (signingKeyBytes.Length < 32)
    throw new InvalidOperationException("The JWT signing key must contain at least 32 bytes.");

var issuer = builder.Configuration["Jwt:Issuer"] ?? "PharmaFlow.Api";
var audience = builder.Configuration["Jwt:Audience"] ?? "PharmaFlow.Client";
builder.Services.AddSingleton(new JwtSigningConfiguration(signingKey, issuer, audience));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = JwtRegisteredClaimNames.Sub
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (builder.Environment.IsDevelopment())
        {
            policy
                .SetIsOriginAllowed(origin =>
                {
                    if (origin == "null")
                        return true;

                    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                        return false;

                    return uri.Scheme == Uri.UriSchemeHttp &&
                           (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                            uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase));
                })
                .AllowAnyHeader()
                .AllowAnyMethod()
                .WithExposedHeaders("Content-Disposition");
            return;
        }

        var origins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>() ?? [];
        policy.WithOrigins(origins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Content-Disposition");
    });
});

builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit =
        builder.Configuration.GetValue<long?>("Storage:MaxFileSizeBytes") ?? 10 * 1024 * 1024;
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "PharmaFlow API", Version = "v1" });
    options.IncludeXmlComments(
        Path.Combine(AppContext.BaseDirectory, "PharmaFlow.Api.xml"),
        includeControllerXmlComments: true);
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a JWT bearer token."
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var seedPassword = builder.Configuration["SeedAdmin:Password"]
        ?? Environment.GetEnvironmentVariable("PHARMAFLOW_SEED_ADMIN_PASSWORD");
    await scope.ServiceProvider.GetRequiredService<AdminSeedService>()
        .EnsureDefaultAdminAsync(
            builder.Configuration["SeedAdmin:Email"] ?? "admin@pharmaflow.local",
            builder.Configuration["SeedAdmin:FullName"] ?? "PharmaFlow Administrator",
            seedPassword);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
