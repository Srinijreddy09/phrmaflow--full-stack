using Npgsql;
using PharmaFlow.Api.Models;
namespace PharmaFlow.Api.Repositories;
public class RatingRepository
{
    private readonly NpgsqlDataSource _db; public RatingRepository(NpgsqlDataSource db)=>_db=db;
    public async Task<Guid> CreateAsync(Rating x){x.Id=x.Id==Guid.Empty?Guid.NewGuid():x.Id;await using var c=_db.CreateCommand("INSERT INTO dev.ratings(id,booking_id,score,comment) VALUES(@id,@booking,@score,@comment);");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("booking",x.BookingId);c.Parameters.AddWithValue("score",x.Score);c.Parameters.AddWithValue("comment",(object?)x.Comment??DBNull.Value);await c.ExecuteNonQueryAsync();return x.Id;}
    public async Task<List<Rating>> GetAllAsync(){await using var c=_db.CreateCommand("SELECT id,booking_id,score,comment,created_at FROM dev.ratings ORDER BY created_at DESC;");await using var r=await c.ExecuteReaderAsync();var a=new List<Rating>();while(await r.ReadAsync())a.Add(new(){Id=r.GetGuid(0),BookingId=r.GetGuid(1),Score=r.GetInt16(2),Comment=r.IsDBNull(3)?null:r.GetString(3),CreatedAt=r.GetDateTime(4)});return a;}
    public async Task<bool> UpdateAsync(Rating x){await using var c=_db.CreateCommand("UPDATE dev.ratings SET score=@score,comment=@comment WHERE id=@id;");c.Parameters.AddWithValue("id",x.Id);c.Parameters.AddWithValue("score",x.Score);c.Parameters.AddWithValue("comment",(object?)x.Comment??DBNull.Value);return await c.ExecuteNonQueryAsync()>0;}
    public async Task<bool> DeleteAsync(Guid id){await using var c=_db.CreateCommand("DELETE FROM dev.ratings WHERE id=@id;");c.Parameters.AddWithValue("id",id);return await c.ExecuteNonQueryAsync()>0;}
}

