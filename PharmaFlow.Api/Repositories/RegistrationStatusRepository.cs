using Npgsql;

namespace PharmaFlow.Api.Repositories;

public class RegistrationStatusRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public RegistrationStatusRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<List<RegistrationStatusItem>> GetRecentAsync(int limit = 20)
    {
        const string sql = """
            SELECT
                r.id,
                l.name,
                l.type,
                u.email,
                r.status,
                r.submitted_at,
                r.decided_at,
                r.admin_remark
            FROM dev.registrations r
            JOIN dev.laboratories l ON l.id = r.laboratory_id
            JOIN dev.users u ON u.id = r.submitted_by_user_id
            ORDER BY r.submitted_at DESC
            LIMIT @limit;
            """;

        await using var command = _dataSource.CreateCommand(sql);
        command.Parameters.AddWithValue("limit", limit);
        await using var reader = await command.ExecuteReaderAsync();

        var registrations = new List<RegistrationStatusItem>();

        while (await reader.ReadAsync())
        {
            registrations.Add(new RegistrationStatusItem
            {
                RegistrationId = reader.GetGuid(0),
                LaboratoryName = reader.GetString(1),
                LaboratoryType = reader.GetString(2),
                Email = reader.GetString(3),
                Status = reader.GetString(4),
                SubmittedAt = reader.GetDateTime(5),
                DecidedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
                AdminRemark = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }

        return registrations;
    }
}

public class RegistrationStatusItem
{
    public Guid RegistrationId { get; set; }
    public string LaboratoryName { get; set; } = string.Empty;
    public string LaboratoryType { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? AdminRemark { get; set; }
}
