using System.Globalization;

namespace GymManagementSystem.MVC.Helpers;

/// <summary>
/// Formats dates, numbers and money so they keep their order when they sit inside Arabic
/// text. An Arabic page reads right to left, so a value such as a date or a price mixed into
/// an Arabic sentence gets reordered by the browser: "500.0 EGP / 60 days" came out as
/// "EGP / 60 days 500.0" and "29 December 2026" came out as "December 29, 2026" with the
/// comma in the wrong place. Each value is built in the order the reader expects for the
/// current language and wrapped in a left-to-right isolate (U+2066 ... U+2069), which tells
/// the browser to lay that run out on its own and leave the surrounding Arabic alone.
/// </summary>
public static class BidiFormat
{
    private const char LeftToRightIsolate = '\u2066';
    private const char PopDirectionalIsolate = '\u2069';

    private static bool IsArabic =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    private static string Isolate(string value) =>
        string.IsNullOrEmpty(value) ? value : $"{LeftToRightIsolate}{value}{PopDirectionalIsolate}";

    /// <summary>Date for a table cell or a detail line: "29 ديسمبر 2026" or "Dec 29, 2026".</summary>
    public static string Date(DateTime value) =>
        Isolate(value.ToString(IsArabic ? "d MMMM yyyy" : "MMM d, yyyy", CultureInfo.CurrentCulture));

    public static string Date(DateTime? value) =>
        value.HasValue ? Date(value.Value) : "-";

    /// <summary>Date and time, for start times and deletion stamps.</summary>
    public static string DateTime(DateTime value) =>
        Isolate(value.ToString(IsArabic ? "d MMMM yyyy - HH:mm" : "MMM d, yyyy - HH:mm", CultureInfo.CurrentCulture));

    public static string DateTime(DateTime? value) =>
        value.HasValue ? DateTime(value.Value) : "-";

    /// <summary>Money with its currency: "500 EGP" or "500 جنيه".</summary>
    public static string Money(decimal value, string unit) =>
        Isolate($"{value.ToString("N0", CultureInfo.CurrentCulture)} {unit}");

    /// <summary>A count against a total, such as seats taken: "12 / 20".</summary>
    public static string Ratio(int value, int total) =>
        Isolate($"{value} / {total}");

    /// <summary>A duration in days: "60 يوم" or "60 days".</summary>
    public static string Days(int days, string unit) =>
        Isolate($"{days} {unit}");

    /// <summary>A phone number, which must never be reordered.</summary>
    public static string Phone(string? phone) =>
        Isolate(phone ?? "-");
}
