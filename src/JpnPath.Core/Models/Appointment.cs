using SQLite;
using JpnPath.Core.Domain.Enums;

namespace JpnPath.Core.Models;

[Table("Appointment")]
public class Appointment
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    public DateTimeOffset ScheduledAt { get; set; }

    [MaxLength(300)]
    public string Location { get; set; } = string.Empty;

    public AppointmentType Type { get; set; } = AppointmentType.Other;

    [MaxLength(2000)]
    public string Notes { get; set; } = string.Empty;

    public bool ReminderEnabled { get; set; } = true;

    public int ReminderHoursBefore { get; set; } = 24;

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
