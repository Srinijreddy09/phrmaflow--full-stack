using Npgsql;
namespace PharmaFlow.Api.DomainServices;
public class WorkflowService
{
    private readonly NpgsqlDataSource _db; public WorkflowService(NpgsqlDataSource db)=>_db=db;
    public async Task<int> ExecuteAsync(string sql,params (string Name,object? Value)[] args){await using var c=_db.CreateCommand(sql);foreach(var a in args)c.Parameters.AddWithValue(a.Name,a.Value??DBNull.Value);return await c.ExecuteNonQueryAsync();}
    public async Task<List<string>> QueryLinesAsync(string sql,Func<NpgsqlDataReader,string> map,params (string Name,object? Value)[] args){await using var c=_db.CreateCommand(sql);foreach(var a in args)c.Parameters.AddWithValue(a.Name,a.Value??DBNull.Value);await using var r=await c.ExecuteReaderAsync();var a2=new List<string>();while(await r.ReadAsync())a2.Add(map(r));return a2;}
}