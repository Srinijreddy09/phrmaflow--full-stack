using Npgsql;
using PharmaFlow.Api.Models;

namespace PharmaFlow.Api.DomainServices;

public class LaboratoryRegistrationService
{
    private readonly NpgsqlDataSource _dataSource;

    public LaboratoryRegistrationService(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task<Guid> RegisterAsync(
        Laboratory laboratory,
        User user,
        string documentPath,
        string originalFilename,
        string documentContentType,
        long documentSizeBytes)
    {
        await using var connection = await _dataSource.OpenConnectionAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        try
        {
            laboratory.Id = Guid.NewGuid();
            user.Id = Guid.NewGuid();
            user.LaboratoryId = laboratory.Id;
            user.Role = laboratory.Type;
            user.Status = "PENDING";
            var registrationId = Guid.NewGuid();

            const string laboratorySql = """
                INSERT INTO dev.laboratories
                (id,name,type,status,description,street_address,city,state,country,postal_code,
                 phone_country_code,phone_number,licence_number,issuing_authority,licence_issued_on,
                 licence_expires_on,working_days,opening_time,closing_time)
                VALUES
                (@id,@name,@type,'ACTIVE',@description,@street,@city,@state,@country,@postal,
                 @countryCode,@phone,@licence,@authority,@issued,@expires,@days,@opening,@closing);
                """;

            await using (var cmd = new NpgsqlCommand(laboratorySql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("id", laboratory.Id);
                cmd.Parameters.AddWithValue("name", laboratory.Name);
                cmd.Parameters.AddWithValue("type", laboratory.Type);
                cmd.Parameters.AddWithValue("description", (object?)laboratory.Description ?? DBNull.Value);
                cmd.Parameters.AddWithValue("street", laboratory.StreetAddress);
                cmd.Parameters.AddWithValue("city", laboratory.City);
                cmd.Parameters.AddWithValue("state", laboratory.State);
                cmd.Parameters.AddWithValue("country", laboratory.Country);
                cmd.Parameters.AddWithValue("postal", laboratory.PostalCode);
                cmd.Parameters.AddWithValue("countryCode", laboratory.PhoneCountryCode);
                cmd.Parameters.AddWithValue("phone", laboratory.PhoneNumber);
                cmd.Parameters.AddWithValue("licence", laboratory.LicenceNumber);
                cmd.Parameters.AddWithValue("authority", laboratory.IssuingAuthority);
                cmd.Parameters.AddWithValue("issued", (object?)laboratory.LicenceIssuedOn ?? DBNull.Value);
                cmd.Parameters.AddWithValue("expires", (object?)laboratory.LicenceExpiresOn ?? DBNull.Value);
                cmd.Parameters.AddWithValue("days", (object?)laboratory.WorkingDays ?? DBNull.Value);
                cmd.Parameters.AddWithValue("opening", (object?)laboratory.OpeningTime ?? DBNull.Value);
                cmd.Parameters.AddWithValue("closing", (object?)laboratory.ClosingTime ?? DBNull.Value);
                await cmd.ExecuteNonQueryAsync();
            }

            const string userSql = """
                INSERT INTO dev.users(id,laboratory_id,full_name,email,password_hash,role,status)
                VALUES(@id,@lab,@name,@email,@hash,@role,'PENDING');
                """;
            await using (var cmd = new NpgsqlCommand(userSql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("id", user.Id);
                cmd.Parameters.AddWithValue("lab", laboratory.Id);
                cmd.Parameters.AddWithValue("name", user.FullName);
                cmd.Parameters.AddWithValue("email", user.Email);
                cmd.Parameters.AddWithValue("hash", user.PasswordHash);
                cmd.Parameters.AddWithValue("role", user.Role);
                await cmd.ExecuteNonQueryAsync();
            }

            const string registrationSql = """
                INSERT INTO dev.registrations
                (id,laboratory_id,submitted_by_user_id,status,submission_attempt)
                VALUES(@id,@lab,@user,'PENDING',1);
                """;
            await using (var cmd = new NpgsqlCommand(registrationSql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("id", registrationId);
                cmd.Parameters.AddWithValue("lab", laboratory.Id);
                cmd.Parameters.AddWithValue("user", user.Id);
                await cmd.ExecuteNonQueryAsync();
            }

            const string documentSql = """
                INSERT INTO dev.registration_documents
                (id,registration_id,uploaded_by_user_id,storage_key,original_filename,content_type,file_size_bytes)
                VALUES(@id,@registration,@user,@storage,@filename,@type,@size);
                """;
            await using (var cmd = new NpgsqlCommand(documentSql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                cmd.Parameters.AddWithValue("registration", registrationId);
                cmd.Parameters.AddWithValue("user", user.Id);
                cmd.Parameters.AddWithValue("storage", documentPath);
                cmd.Parameters.AddWithValue("filename", originalFilename);
                cmd.Parameters.AddWithValue("type", documentContentType);
                cmd.Parameters.AddWithValue("size", documentSizeBytes);
                await cmd.ExecuteNonQueryAsync();
            }

            const string historySql = """
                INSERT INTO dev.registration_status_history
                (id,registration_id,changed_by_user_id,status,remark)
                VALUES(@id,@registration,NULL,'PENDING','Laboratory registration submitted.');
                """;
            await using (var cmd = new NpgsqlCommand(historySql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("id", Guid.NewGuid());
                cmd.Parameters.AddWithValue("registration", registrationId);
                await cmd.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
            return registrationId;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<(string LaboratoryName, string Status, DateTime SubmittedAt, DateTime? DecidedAt, string? Remark)?> GetStatusAsync(Guid registrationId)
    {
        const string sql = """
            SELECT l.name, r.status, r.submitted_at, r.decided_at, r.admin_remark
            FROM dev.registrations r
            JOIN dev.laboratories l ON l.id = r.laboratory_id
            WHERE r.id = @id;
            """;
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", registrationId);
        await using var reader = await cmd.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;
        return (reader.GetString(0), reader.GetString(1), reader.GetDateTime(2), reader.IsDBNull(3) ? null : reader.GetDateTime(3), reader.IsDBNull(4) ? null : reader.GetString(4));
    }
}
