# PharmaFlow API

The API is a self-contained .NET 8 ASP.NET Core application containing the
EF Core entities, `Data/AppDbContext.cs`, migrations, repositories, domain
services, JWT authentication, and PostgreSQL `dev` schema.

## Run locally

From the parent workspace:

```powershell
dotnet run --project .\PharmaFlow.Api\PharmaFlow.Api.csproj
```

The HTTP profile listens on `http://localhost:5000`; Swagger UI is available at
`http://localhost:5000/swagger` in Development. On startup, the API applies
pending EF Core migrations and ensures the default administrator exists.
Configure `ConnectionStrings:Postgres` and `SeedAdmin:Password` for the
environment. Outside Development, also set `PHARMAFLOW_JWT_SIGNING_KEY` (at
least 32 bytes) and `SeedAdmin:Password` through a secret store or environment
configuration.

Development CORS allows local origins. Production CORS uses `Cors:Origins`.
Uploads are stored under `App_Data/uploads` by default; configure
`Storage:RootPath` and `Storage:MaxFileSizeBytes` as needed.

## Authentication and development integrations

Sign in at `POST /api/auth/login` and send the returned token as
`Authorization: Bearer <token>`. Endpoint authorization is role-based
(`ADMIN`, `REQUESTER`, or `PROVIDER`), and provider/requester operations are
restricted to the laboratory in the token.

Password reset tokens are returned only in Development. Email delivery is not
configured, so password-reset requests return `503 Service Unavailable` outside
Development. Development uses an ephemeral JWT signing key unless one is
configured, so tokens become invalid after an API process restart.

The sibling `PHRMAFLOW` folder contains the static vanilla-JavaScript client,
which calls the resource-oriented API routes. The
[`PharmaFlow.Api.http`](./PharmaFlow.Api.http) file contains sample requests
for the controllers.
