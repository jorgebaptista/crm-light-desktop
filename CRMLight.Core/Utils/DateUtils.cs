using CRMLight.Core.Models;

namespace CRMLight.Core.Utils;

public static class DateUtils
{
    public static DateTime NextBirthday(DateTime birthDate, DateTime from)
    {
        var dayInThisYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(from.Year, birthDate.Month));
        var next = new DateTime(from.Year, birthDate.Month, dayInThisYear);
        if (next <= from)
        {
            var year = from.Year + 1;
            var dayInNextYear = Math.Min(birthDate.Day, DateTime.DaysInMonth(year, birthDate.Month));
            next = new DateTime(year, birthDate.Month, dayInNextYear);
        }
        return next;
    }

    public static bool IsBirthdayInCurrentWeek(DateTime birthDate, DateTime today, DayOfWeek weekStart = DayOfWeek.Monday)
    {
        // Determine start and end of the current week (inclusive)
        int diff = ((int)today.DayOfWeek - (int)weekStart + 7) % 7;
        var start = today.Date.AddDays(-diff);
        var end = start.AddDays(6);

        // Build candidate dates for the birthday within the week window accounting for year boundaries and leap days
        var cand1 = SafeDate(start.Year, birthDate.Month, birthDate.Day);
        var cand2 = SafeDate(end.Year, birthDate.Month, birthDate.Day);

        return (cand1 >= start && cand1 <= end) || (cand2 >= start && cand2 <= end);
    }

    private static DateTime SafeDate(int year, int month, int day)
    {
        var d = Math.Min(day, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, d);
    }

    public static DateTime? CalculateQuotaDueDate(DateTime? joinDate, TipoQuota quotaType)
    {
        return !joinDate.HasValue
            ? null
            : quotaType switch
            {
                TipoQuota.Semestral => joinDate.Value.AddMonths(6),
                TipoQuota.Anual => joinDate.Value.AddYears(1),
                TipoQuota.Bianual => joinDate.Value.AddYears(2),
                _ => joinDate.Value.AddMonths(6)
            };
    }
}