using System.Collections.Generic;
using System.Globalization;

namespace GymManagementSystem.BLL.Common;

/// <summary>
/// Formats dates, numbers and money so they keep their order when they sit inside Arabic
/// text. An Arabic page reads right to left, so a value mixed into Arabic gets reordered by
/// the browser: a date came out as month-year-day instead of day-month-year, and a price
/// came out as "EGP / 60 days 500" instead of "500 EGP / 60 days".
/// The rule that actually works, checked in the browser: isolate each run of digits on its
/// own (U+2066 ... U+2069) and leave the Arabic word between them in the page's own
/// direction. Wrapping a whole "29 ديسمبر 2026" in one isolate does not work - it pushes the
/// month name to the far end.
/// </summary>
public static class BidiFormat
{
    private const char LeftToRightIsolate = '\u2066';
    private const char PopDirectionalIsolate = '\u2069';

    private static bool IsArabic =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    private static string Num(object? value) =>
        $"{LeftToRightIsolate}{value}{PopDirectionalIsolate}";

    /// <summary>Date for a table cell or a detail line: "29 ديسمبر 2026" or "Dec 29, 2026".</summary>
    public static string Date(DateTime value)
    {
        var culture = CultureInfo.CurrentCulture;
        return IsArabic
            ? $"{Num(value.Day)} {value.ToString("MMMM", culture)} {Num(value.Year)}"
            : value.ToString("MMM d, yyyy", culture);
    }

    public static string Date(DateTime? value) => value.HasValue ? Date(value.Value) : "-";

    /// <summary>Date with its weekday, for page headers.</summary>
    public static string LongDate(DateTime value)
    {
        var culture = CultureInfo.CurrentCulture;
        return IsArabic
            ? $"{value.ToString("dddd", culture)} {Num(value.Day)} {value.ToString("MMMM", culture)} {Num(value.Year)}"
            : value.ToString("dddd, MMM d, yyyy", culture);
    }

    /// <summary>Date and time, for start times and deletion stamps.</summary>
    public static string DateTime(DateTime value) => $"{Date(value)} - {Num(value.ToString("HH:mm", CultureInfo.CurrentCulture))}";

    public static string DateTime(DateTime? value) => value.HasValue ? DateTime(value.Value) : "-";

    /// <summary>Money with its currency: "500 EGP" or "500 جنيه".</summary>
    public static string Money(decimal value, string unit) =>
        string.IsNullOrWhiteSpace(unit)
            ? Num(value.ToString("N0", CultureInfo.CurrentCulture))
            : $"{Num(value.ToString("N0", CultureInfo.CurrentCulture))} {unit}";

    /// <summary>A count against a total, such as seats taken: "12 / 20".</summary>
    public static string Ratio(int value, int total) =>
        $"{LeftToRightIsolate}{value} / {total}{PopDirectionalIsolate}";

    /// <summary>A duration in days: "60 يوم" or "60 days".</summary>
    public static string Days(int days, string unit) => $"{Num(days)} {unit}";

    /// <summary>A value made only of Latin words, digits and separators, such as
    /// "500 EGP / 60 days" or "Session starts 2027-01-01 10:00": isolating the whole run keeps
    /// it in the order it was written, which is right when no Arabic sits inside it.</summary>
    public static string Ltr(string value) =>
        string.IsNullOrEmpty(value) ? value : $"{LeftToRightIsolate}{value}{PopDirectionalIsolate}";

    /// <summary>A phone number, which must never be reordered.</summary>
    public static string Phone(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? "-" : Num(phone);

    /// <summary>
    /// A length of time in words: "ساعة و30 دقيقة", "ساعتان", "يومان و3 ساعات", or
    /// "1 hour 30 minutes". A duration printed as 01:30:00 makes the reader decode it.
    /// </summary>
    public static string Duration(TimeSpan value)
    {
        if (value < TimeSpan.Zero)
            value = value.Negate();

        var days = value.Days;
        var hours = value.Hours;
        var minutes = value.Minutes;

        if (IsArabic)
        {
            var parts = new List<string>();
            if (days > 0) parts.Add(ArabicCount(days, "يوم", "يومان", "أيام", "يومًا"));
            if (hours > 0) parts.Add(ArabicCount(hours, "ساعة", "ساعتان", "ساعات", "ساعة"));
            if (minutes > 0) parts.Add(ArabicCount(minutes, "دقيقة", "دقيقتان", "دقائق", "دقيقة"));
            if (parts.Count == 0) parts.Add("أقل من دقيقة");
            return string.Join(" و", parts);
        }

        var words = new List<string>();
        if (days > 0) words.Add($"{days} day{(days == 1 ? "" : "s")}");
        if (hours > 0) words.Add($"{hours} hour{(hours == 1 ? "" : "s")}");
        if (minutes > 0) words.Add($"{minutes} minute{(minutes == 1 ? "" : "s")}");
        if (words.Count == 0) words.Add("under a minute");
        return string.Join(" ", words);
    }

    /// <summary>Arabic counts: 1 and 2 have their own words, 3-10 take the plural, 11+ the singular.</summary>
    private static string ArabicCount(int count, string singular, string dual, string plural, string many)
    {
        if (count == 1) return singular;
        if (count == 2) return dual;
        if (count is >= 3 and <= 10) return $"{Num(count)} {plural}";
        return $"{Num(count)} {many}";
    }
}
