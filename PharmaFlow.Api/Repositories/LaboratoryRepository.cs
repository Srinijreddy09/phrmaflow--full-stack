using Npgsql;
using PharmaFlow.Api.Models;

namespace PharmaFlow.Api.Repositories;

public class LaboratoryRepository
{
    private readonly NpgsqlDataSource _dataSource;
    public LaboratoryRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task<Guid> CreateAsync(Laboratory x)
    {
        x.Id = x.Id == Guid.Empty ? Guid.NewGuid() : x.Id;
        const string sql = """
        INSERT INTO dev.laboratories
        (id,name,type,status,description,street_address,city,state,country,postal_code,phone_country_code,phone_number,licence_number,issuing_authority,licence_issued_on,licence_expires_on,working_days,opening_time,closing_time)
        VALUES (@id,@name,@type,@status,@description,@street,@city,@state,@country,@postal,@countryCode,@phone,@licence,@authority,@issued,@expires,@days,@opening,@closing);
        """;
        await using var cmd = _dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue("id", x.Id); cmd.Parameters.AddWithValue("name", x.Name); cmd.Parameters.AddWithValue("type", x.Type); cmd.Parameters.AddWithValue("status", x.Status);
        cmd.Parameters.AddWithValue("description", (object?)x.Description ?? DBNull.Value); cmd.Parameters.AddWithValue("street", x.StreetAddress); cmd.Parameters.AddWithValue("city", x.City); cmd.Parameters.AddWithValue("state", x.State); cmd.Parameters.AddWithValue("country", x.Country); cmd.Parameters.AddWithValue("postal", x.PostalCode); cmd.Parameters.AddWithValue("countryCode", x.PhoneCountryCode); cmd.Parameters.AddWithValue("phone", x.PhoneNumber); cmd.Parameters.AddWithValue("licence", x.LicenceNumber); cmd.Parameters.AddWithValue("authority", x.IssuingAuthority); cmd.Parameters.AddWithValue("issued", (object?)x.LicenceIssuedOn ?? DBNull.Value); cmd.Parameters.AddWithValue("expires", (object?)x.LicenceExpiresOn ?? DBNull.Value); cmd.Parameters.AddWithValue("days", (object?)x.WorkingDays ?? DBNull.Value); cmd.Parameters.AddWithValue("opening", (object?)x.OpeningTime ?? DBNull.Value); cmd.Parameters.AddWithValue("closing", (object?)x.ClosingTime ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(); return x.Id;
    }

    public async Task<List<Laboratory>> GetAllAsync()
    {
        const string sql = "SELECT id,name,type,status,description,street_address,city,state,country,postal_code,phone_country_code,phone_number,licence_number,issuing_authority,licence_issued_on,licence_expires_on,working_days,opening_time,closing_time,created_at,updated_at FROM dev.laboratories ORDER BY name;";
        await using var cmd = _dataSource.CreateCommand(sql); await using var r = await cmd.ExecuteReaderAsync(); var list = new List<Laboratory>();
        while (await r.ReadAsync()) list.Add(Map(r)); return list;
    }

    public async Task<bool> UpdateAsync(Laboratory x)
    {
        const string sql = "UPDATE dev.laboratories SET name=@name,status=@status,description=@description,phone_number=@phone,working_days=@days,opening_time=@opening,closing_time=@closing,updated_at=CURRENT_TIMESTAMP WHERE id=@id;";
        await using var cmd = _dataSource.CreateCommand(sql); cmd.Parameters.AddWithValue("id",x.Id); cmd.Parameters.AddWithValue("name",x.Name); cmd.Parameters.AddWithValue("status",x.Status); cmd.Parameters.AddWithValue("description",(object?)x.Description??DBNull.Value); cmd.Parameters.AddWithValue("phone",x.PhoneNumber); cmd.Parameters.AddWithValue("days",(object?)x.WorkingDays??DBNull.Value); cmd.Parameters.AddWithValue("opening",(object?)x.OpeningTime??DBNull.Value); cmd.Parameters.AddWithValue("closing",(object?)x.ClosingTime??DBNull.Value); return await cmd.ExecuteNonQueryAsync()>0;
    }
    public async Task<bool> DeleteAsync(Guid id){await using var cmd=_dataSource.CreateCommand("DELETE FROM dev.laboratories WHERE id=@id;");cmd.Parameters.AddWithValue("id",id);return await cmd.ExecuteNonQueryAsync()>0;}
    private static Laboratory Map(NpgsqlDataReader r)=>new(){Id=r.GetGuid(0),Name=r.GetString(1),Type=r.GetString(2),Status=r.GetString(3),Description=r.IsDBNull(4)?null:r.GetString(4),StreetAddress=r.GetString(5),City=r.GetString(6),State=r.GetString(7),Country=r.GetString(8),PostalCode=r.GetString(9),PhoneCountryCode=r.GetString(10),PhoneNumber=r.GetString(11),LicenceNumber=r.GetString(12),IssuingAuthority=r.GetString(13),LicenceIssuedOn=r.IsDBNull(14)?null:r.GetFieldValue<DateOnly>(14),LicenceExpiresOn=r.IsDBNull(15)?null:r.GetFieldValue<DateOnly>(15),WorkingDays=r.IsDBNull(16)?null:r.GetFieldValue<string[]>(16),OpeningTime=r.IsDBNull(17)?null:r.GetFieldValue<TimeOnly>(17),ClosingTime=r.IsDBNull(18)?null:r.GetFieldValue<TimeOnly>(18),CreatedAt=r.GetDateTime(19),UpdatedAt=r.GetDateTime(20)};
}
