using Npgsql;

namespace PharmaFlow.Api.DomainServices;

public class AdminSeedService
{
    private readonly NpgsqlDataSource _dataSource;

    public AdminSeedService(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task EnsureDefaultAdminAsync(
        string email,
        string fullName,
        string? password)
    {
        const string checkSql = """
            SELECT id
            FROM dev.users
            WHERE role = 'ADMIN'
              AND lower(email) = lower(@email)
            LIMIT 1;
            """;

        await using (var check = _dataSource.CreateCommand(checkSql))
        {
            check.Parameters.AddWithValue("email", email);

            var existing = await check.ExecuteScalarAsync();

            if (existing is not null)
                return;
        }

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                "Configure SeedAdmin:Password or PHARMAFLOW_SEED_ADMIN_PASSWORD to create the default administrator.");

        const string insertSql = """
            INSERT INTO dev.users
            (
                id,
                laboratory_id,
                full_name,
                email,
                password_hash,
                role,
                status
            )
            VALUES
            (
                @id,
                NULL,
                @fullName,
                @email,
                @passwordHash,
                'ADMIN',
                'APPROVED'
            );
            """;

        await using var command = _dataSource.CreateCommand(insertSql);

        command.Parameters.AddWithValue("id", Guid.NewGuid());
        command.Parameters.AddWithValue("fullName", fullName);
        command.Parameters.AddWithValue("email", email);
        command.Parameters.AddWithValue(
            "passwordHash",
            AuthService.HashPassword(password));

        await command.ExecuteNonQueryAsync();
    }
}
