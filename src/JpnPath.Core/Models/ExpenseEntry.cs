using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

/// <summary>
/// A simple post-arrival expense record. The application is not a banking
/// application and never stores bank credentials or account numbers.
/// </summary>
[Table("ExpenseEntry")]
public class ExpenseEntry
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public ExpenseCategory Category { get; set; } = ExpenseCategory.Other;

    /// <summary>Amount in Japanese yen.</summary>
    public decimal AmountJpy { get; set; }

    public DateTimeOffset SpentOn { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
