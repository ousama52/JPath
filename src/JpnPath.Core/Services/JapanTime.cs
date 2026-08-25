namespace JpnPath.Core.Services;

/// <summary>
/// Abstracts "now" so date logic is testable, and settles which clock a deadline
/// is judged against.
///
/// Immigration deadlines are Japanese calendar dates. A user in Myanmar is two and
/// a half hours behind Japan, so comparing against the device local date can put a
/// deadline a day out. Every date comparison in this application therefore happens
/// in Japan Standard Time.
/// </summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }

    /// <summary>The current instant expressed in Japan Standard Time.</summary>
    DateTimeOffset JapanNow { get; }

    /// <summary>Today in Japan, as a date with no time component.</summary>
    DateOnly JapanToday { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;

    public DateTimeOffset JapanNow => JapanTime.ToJapan(DateTimeOffset.UtcNow);

    public DateOnly JapanToday => DateOnly.FromDateTime(JapanNow.Date);
}

/// <summary>Japan Standard Time helpers. JST has no daylight saving.</summary>
public static class JapanTime
{
    /// <summary>Japan Standard Time is UTC+09:00 all year.</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(9);

    public static DateTimeOffset ToJapan(DateTimeOffset instant) => instant.ToOffset(Offset);

    public static DateOnly DateInJapan(DateTimeOffset instant) =>
        DateOnly.FromDateTime(ToJapan(instant).Date);

    /// <summary>
    /// Builds an instant for a Japanese calendar date at a given local time.
    /// Used so a deadline the user entered as a date keeps that date.
    /// </summary>
    public static DateTimeOffset FromJapanDate(DateOnly date, TimeOnly? time = null)
    {
        var timeOfDay = time ?? new TimeOnly(9, 0);
        return new DateTimeOffset(date.Year, date.Month, date.Day, timeOfDay.Hour, timeOfDay.Minute, 0, Offset);
    }

    /// <summary>
    /// Whole days from one instant to another, counted in Japanese calendar days.
    /// Negative when the target is in the past.
    /// </summary>
    public static int DaysUntil(DateTimeOffset from, DateTimeOffset target) =>
        DateInJapan(target).DayNumber - DateInJapan(from).DayNumber;
}
