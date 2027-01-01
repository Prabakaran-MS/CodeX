namespace CoreX.LicentaraExample;

using System;

internal sealed record LicenseScenario(string Name, DateTimeOffset Start, DateTimeOffset Expiry,
    DateTimeOffset IssuedAt, string ExpectedCode)
{
    internal static LicenseScenario[] CreateAll(DateTimeOffset time)
    {
        DateTimeOffset now = DateTimeOffset.FromUnixTimeSeconds(time.ToUnixTimeSeconds());
        DateTimeOffset activeStart = now.AddMinutes(-1);
        return new[]
        {
            new LicenseScenario("1-day", activeStart, activeStart.AddDays(1), now, "valid"),
            new LicenseScenario("7-day", activeStart, activeStart.AddDays(7), now, "valid"),
            new LicenseScenario("30-day", activeStart, activeStart.AddDays(30), now, "valid"),
            new LicenseScenario("1-year", activeStart, activeStart.AddYears(1), now, "valid"),
            new LicenseScenario("expired", now.AddDays(-2), now.AddDays(-1), now.AddDays(-2), "expired"),
            new LicenseScenario("not-yet-valid", now.AddDays(1), now.AddDays(31), now, "not_yet_valid")
        };
    }
}
