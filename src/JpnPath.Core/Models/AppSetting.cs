using SQLite;

namespace JpnPath.Core.Models;

/// <summary>A small key and value store for non-sensitive local preferences.</summary>
[Table("AppSetting")]
public class AppSetting
{
    [PrimaryKey, MaxLength(120)]
    public string Key { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string Value { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
