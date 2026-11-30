using System.Security.Cryptography;
using Npgsql;
using PharmaFlow.Api.Models;

namespace PharmaFlow.Api.DomainServices;

public record LoginResult(bool Success, string Message, User? User, string? LaboratoryName);

public class AuthService
{
    private readonly NpgsqlDataSource _db;
    public AuthService(NpgsqlDataSource db) => _db = db;

    public async Task<LoginResult> LoginAsync(string email, string password)
    {
        const string sql = """
            SELECT u.id,u.laboratory_id,u.full_name,u.email,u.password_hash,u.role,u.status,
                   COALESCE(l.name,'Administrator')
            FROM dev.users u
            LEFT JOIN dev.laboratories l ON l.id=u.laboratory_id
            WHERE lower(u.email)=lower(@email);
            """;
        await using var c=_db.CreateCommand(sql); c.Parameters.AddWithValue("email",email.Trim());
        await using var r=await c.ExecuteReaderAsync();
        if(!await r.ReadAsync()) return new(false,"Invalid email or password.",null,null);
        var hash=r.GetString(4); if(!VerifyPassword(password,hash)) return new(false,"Invalid email or password.",null,null);
        var user=new User{Id=r.GetGuid(0),LaboratoryId=r.IsDBNull(1)?null:r.GetGuid(1),FullName=r.GetString(2),Email=r.GetString(3),PasswordHash=hash,Role=r.GetString(5),Status=r.GetString(6)};
        if(user.Status!="APPROVED") return new(false,$"Account status is {user.Status}. Administrator approval is required.",user,r.GetString(7));
        return new(true,"Login successful.",user,r.GetString(7));
    }

    public static string HashPassword(string password)
    {var salt=RandomNumberGenerator.GetBytes(16);var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,100000,HashAlgorithmName.SHA256,32);return $"PBKDF2-SHA256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";}
    public static bool VerifyPassword(string password,string stored)
    {try{var p=stored.Split('$');if(p.Length!=4||p[0]!="PBKDF2-SHA256")return false;var iterations=int.Parse(p[1]);var salt=Convert.FromBase64String(p[2]);var expected=Convert.FromBase64String(p[3]);var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,iterations,HashAlgorithmName.SHA256,expected.Length);return CryptographicOperations.FixedTimeEquals(expected,actual);}catch{return false;}}
}
