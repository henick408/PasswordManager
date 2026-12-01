using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace PasswordManager.Model;

[Table("user_keys")]
public class UserKeys : BaseModel
{
    [PrimaryKey("user_id", false)]
    public string UserId { get; set; } = string.Empty;

    [Column("kdf_version")]
    public short KdfVersion { get; set; }

    [Column("wrapped_vault_key")]
    public string WrappedVaultKey { get; set; } = string.Empty;
}
