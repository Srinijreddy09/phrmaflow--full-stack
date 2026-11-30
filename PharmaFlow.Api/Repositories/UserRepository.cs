using Npgsql;
using PharmaFlow.Api.Models;
namespace PharmaFlow.Api.Repositories;
public class UserRepository
{
    private readonly NpgsqlDataSource _db; public UserRepository(NpgsqlDataSource db)=>_db=db;
    public async Task<Guid> CreateAsync(User x){x.Id=x.Id==Guid.Empty?Guid.NewGuid():x.Id;await using var c=_db.CreateCommand("INSERT INTO dev.users(id,laboratory_id,full_name,email,password_hash,role,status) VALUES(@id,@lab,@name,@email,@hash,@role,@status);");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("lab",(object?)x.LaboratoryId??DBNull.Value);c.Parameters.AddWithValue("name",x.FullName);c.Parameters.AddWithValue("email",x.Email);c.Parameters.AddWithValue("hash",x.PasswordHash);c.Parameters.AddWithValue("role",x.Role);c.Parameters.AddWithValue("status",x.Status);await c.ExecuteNonQueryAsync();return x.Id;}
    public async Task<List<User>> GetAllAsync(){await using var c=_db.CreateCommand("SELECT id,laboratory_id,full_name,email,password_hash,role,status,created_at,updated_at FROM dev.users ORDER BY full_name;");await using var r=await c.ExecuteReaderAsync();var a=new List<User>();while(await r.ReadAsync())a.Add(new(){Id=r.GetGuid(0),LaboratoryId=r.IsDBNull(1)?null:r.GetGuid(1),FullName=r.GetString(2),Email=r.GetString(3),PasswordHash=r.GetString(4),Role=r.GetString(5),Status=r.GetString(6),CreatedAt=r.GetDateTime(7),UpdatedAt=r.GetDateTime(8)});return a;}
    public async Task<bool> UpdateAsync(User x){await using var c=_db.CreateCommand("UPDATE dev.users SET full_name=@name,email=@email,role=@role,status=@status,updated_at=CURRENT_TIMESTAMP WHERE id=@id;");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("name",x.FullName);c.Parameters.AddWithValue("email",x.Email);c.Parameters.AddWithValue("role",x.Role);c.Parameters.AddWithValue("status",x.Status);return await c.ExecuteNonQueryAsync()>0;}
    public async Task<bool> DeleteAsync(Guid id){await using var c=_db.CreateCommand("DELETE FROM dev.users WHERE id=@id;");c.Parameters.AddWithValue("id",id);return await c.ExecuteNonQueryAsync()>0;}
}
