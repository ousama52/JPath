using JpnPath.Core.Services;

namespace JpnPath.Core.Tests.TestSupport;

/// <summary>
/// A clock the tests control. Date logic is judged in Japan Standard Time, so a
/// fixed instant is the only way these assertions can be stable.
/// </summary>
public sealed class TestClock : IClock
{
    public TestClock(DateTimeOffset now)
    {
        UtcNow = now.ToUniversalTime();
    }

    /// <summary>Defaults to a fixed instant so a test never depends on the real date.</summary>
    public TestClock()
        : this(new DateTimeOffset(2026, 6, 1, 3, 0, 0, TimeSpan.Zero))
    {
    }

    public DateTimeOffset UtcNow { get; set; }

    public DateTimeOffset JapanNow => JapanTime.ToJapan(UtcNow);

    public DateOnly JapanToday => DateOnly.FromDateTime(JapanNow.Date);

    public void Advance(TimeSpan amount) => UtcNow = UtcNow.Add(amount);
}
