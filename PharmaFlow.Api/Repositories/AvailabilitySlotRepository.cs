using Npgsql;
using PharmaFlow.Api.Models;
namespace PharmaFlow.Api.Repositories;
public class AvailabilitySlotRepository
{
    private readonly NpgsqlDataSource _db; public AvailabilitySlotRepository(NpgsqlDataSource db)=>_db=db;
    public async Task<Guid> CreateAsync(AvailabilitySlot x){x.Id=x.Id==Guid.Empty?Guid.NewGuid():x.Id;await using var c=_db.CreateCommand("INSERT INTO dev.availability_slots(id,service_id,available_on,starts_at,ends_at,status) VALUES(@id,@service,@date,@start,@end,@status);");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("service",x.ServiceId);c.Parameters.AddWithValue("date",x.AvailableOn);c.Parameters.AddWithValue("start",x.StartsAt);c.Parameters.AddWithValue("end",x.EndsAt);c.Parameters.AddWithValue("status",x.Status);await c.ExecuteNonQueryAsync();return x.Id;}
    public async Task<List<AvailabilitySlot>> GetAllAsync(){await using var c=_db.CreateCommand("SELECT id,service_id,available_on,starts_at,ends_at,status,created_at,updated_at FROM dev.availability_slots ORDER BY available_on,starts_at;");await using var r=await c.ExecuteReaderAsync();var a=new List<AvailabilitySlot>();while(await r.ReadAsync())a.Add(new(){Id=r.GetGuid(0),ServiceId=r.GetGuid(1),AvailableOn=r.GetFieldValue<DateOnly>(2),StartsAt=r.GetFieldValue<TimeOnly>(3),EndsAt=r.GetFieldValue<TimeOnly>(4),Status=r.GetString(5),CreatedAt=r.GetDateTime(6),UpdatedAt=r.GetDateTime(7)});return a;}
    public async Task<bool> UpdateAsync(AvailabilitySlot x){await using var c=_db.CreateCommand("UPDATE dev.availability_slots SET available_on=@date,starts_at=@start,ends_at=@end,status=@status,updated_at=CURRENT_TIMESTAMP WHERE id=@id;");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("date",x.AvailableOn);c.Parameters.AddWithValue("start",x.StartsAt);c.Parameters.AddWithValue("end",x.EndsAt);c.Parameters.AddWithValue("status",x.Status);return await c.ExecuteNonQueryAsync()>0;}
    public async Task<bool> DeleteAsync(Guid id){await using var c=_db.CreateCommand("DELETE FROM dev.availability_slots WHERE id=@id;");c.Parameters.AddWithValue("id",id);return await c.ExecuteNonQueryAsync()>0;}
}
