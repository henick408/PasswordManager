using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace PasswordManager.Model;

[Table("password")]
public class EncryptedPassword : BaseModel
{
    [PrimaryKey("id", true)]
    public Guid Id { get; set; }

    [Column("nonce")]
    public string Nonce { get; set; } = string.Empty;

    [Column("tag")]
    public string Tag { get; set; } = string.Empty;

    [Column("content")]
    public string Content { get; set; } = string.Empty;

    [Column("version")]
    public short Version { get; set; }
}
