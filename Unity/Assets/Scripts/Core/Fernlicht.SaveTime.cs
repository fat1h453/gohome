using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

// Zeitpunkt der letzten Speicherung: messen, ablegen und so schreiben, wie es der Spieler im Betriebssystem
// eingestellt hat. Unitys eigene .NET-Umgebung (Mono) kennt persönliche Regionaleinstellungen nicht zuverlässig,
// deshalb wird Windows direkt gefragt. Unter Proton beantwortet Wine dieselben Aufrufe mit den Werten von SteamOS.
// Schlägt ein Aufruf fehl oder läuft das Spiel woanders, gelten CultureInfo und TimeZoneInfo.
public sealed partial class Fernlicht
{
    const string SavedAtKey = "fernlicht.savedAt";
    const string SavedAtForm = "yyyy-MM-dd'T'HH:mm:ss.fffffff"; // dazu zwei Nullen und "Z"

    DateTime? savedAt; // letzte Speicherung in UTC, null = nie oder unbekannt (Spielstand aus älterer Version)

    /// <summary>Liest den Zeitpunkt der letzten Speicherung.</summary>
    void LoadSavedAt()
    {
        string text = PlayerPrefs.GetString(SavedAtKey, "");
        savedAt = null;
        if (
            text.Length >= 27
            && DateTime.TryParseExact(
                text.Substring(0, 27),
                SavedAtForm,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out DateTime moment
            )
        )
            savedAt = moment;
    }

    /// <summary>Text für den Speicher: UTC nach ISO 8601 mit neun Nachkommastellen.</summary>
    static string StampOf(DateTime moment) =>
        moment.ToString(SavedAtForm, CultureInfo.InvariantCulture) + "00Z";

    /// <summary>
    /// Nanosekunden innerhalb der Sekunde, neun Stellen. Windows und .NET zählen in Schritten von 100 ns, die
    /// letzten beiden Stellen sind also immer 0. Genauer lässt sich die Uhr des Rechners nicht ablesen.
    /// </summary>
    static string NanosOf(DateTime moment) =>
        (moment.Ticks % TimeSpan.TicksPerSecond * 100).ToString("000000000", CultureInfo.InvariantCulture);

    /// <summary>Datum, Uhrzeit und Zeitzone eines Zeitpunkts nach den Einstellungen des Betriebssystems.</summary>
    static (string date, string time, string zone) DescribeMoment(DateTime utc, bool longDate)
    {
        TimeSpan offset = LocalOffset(utc);
        return DescribeMoment(utc, longDate, null, offset);
    }

    /// <summary>Wie oben für eine bestimmte Region wie "de-DE" (null = die des Spielers) und Zeitverschiebung.</summary>
    static (string date, string time, string zone) DescribeMoment(
        DateTime utc,
        bool longDate,
        string region,
        TimeSpan offset
    )
    {
        DateTime local = DateTime.SpecifyKind(utc + offset, DateTimeKind.Unspecified);
        return (DateText(local, longDate, region), TimeText(local, region), ZoneText(offset));
    }

    static string ZoneText(TimeSpan offset) =>
        (offset < TimeSpan.Zero ? "UTC-" : "UTC+")
        + offset.ToString("hh\\:mm", CultureInfo.InvariantCulture);

    /// <summary>Datum in der Reihenfolge und mit den Trennzeichen der Region, das Jahr immer vollständig.</summary>
    static string DateText(DateTime local, bool longDate, string region)
    {
        if (longDate)
        {
            string text = Speak(local, RegionValue(region, LongDatePattern), region, false);
            if (HoloCovers(text))
                return text;
        }
        string pattern = WholeYear(RegionValue(region, ShortDatePattern));
        string date = Speak(local, pattern, region, false);
        if (HoloCovers(date))
            return date;
        // Schriftzeichen, die der Hologrammschrift fehlen: erst ohne die festen Zusätze der Region, dann nach ISO 8601
        date = Speak(local, WithoutForeignText(pattern), region, false);
        return HoloCovers(date)
            ? date
            : local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>Uhrzeit nach der Region (12 oder 24 Stunden), hinter den Sekunden die Nanosekunden.</summary>
    static string TimeText(DateTime local, string region)
    {
        string comma = RegionValue(region, DecimalSign);
        if (!HoloCovers(comma))
            comma = ".";
        string pattern = WithNanos(RegionValue(region, TimePattern), comma + NanosOf(local));
        string time = Speak(local, pattern, region, true);
        if (HoloCovers(time))
            return time;
        // Vor- und nachmittags in fremder Schrift wird zu AM und PM
        time = Speak(local, WithoutForeignText(pattern), "en-US", true);
        return HoloCovers(time)
            ? time
            : local.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + "." + NanosOf(local);
    }

    /// <summary>Setzt die Nanosekunden als festen Text hinter die Sekunden des Musters.</summary>
    static string WithNanos(string pattern, string fraction)
    {
        int end = -1;
        bool quoted = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            if (pattern[i] == '\'')
                quoted = !quoted;
            else if (!quoted && pattern[i] == 's')
                end = i + 1;
        }
        if (end < 0) // eine eigene Einstellung ohne Sekunden
            return "HH:mm:ss'" + fraction + "'";
        return pattern.Substring(0, end) + "'" + fraction + "'" + pattern.Substring(end);
    }

    /// <summary>Macht aus einem zweistelligen Jahr ein vollständiges.</summary>
    static string WholeYear(string pattern)
    {
        var result = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < pattern.Length; )
        {
            char c = pattern[i];
            if (c == '\'')
                quoted = !quoted;
            if (quoted || c != 'y')
            {
                result.Append(c);
                i++;
                continue;
            }
            int run = 0;
            while (i < pattern.Length && pattern[i] == 'y')
            {
                run++;
                i++;
            }
            result.Append('y', Math.Max(4, run));
        }
        return result.ToString();
    }

    /// <summary>Entfernt feste Texte aus einem Muster, die sich nicht darstellen lassen, zum Beispiel "г.".</summary>
    static string WithoutForeignText(string pattern)
    {
        var result = new StringBuilder();
        string[] parts = pattern.Split('\'');
        for (int i = 0; i < parts.Length; i++)
        {
            bool quoted = i % 2 == 1;
            if (quoted && HoloCovers(parts[i]))
                result.Append('\'').Append(parts[i]).Append('\'');
            else if (!quoted)
                foreach (char c in parts[i])
                    if (HoloCovers(c.ToString()))
                        result.Append(c);
        }
        return result.ToString().Trim();
    }

    /// <summary>Ersetzt besondere Leerzeichen und entfernt unsichtbare Zeichen für die Schreibrichtung.</summary>
    static string PlainSpaces(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (char c in text)
            if (char.IsWhiteSpace(c))
                result.Append(' ');
            else if (char.GetUnicodeCategory(c) != UnicodeCategory.Format)
                result.Append(c);
        return result.ToString().Trim();
    }

    // Kennungen für GetLocaleInfoEx
    const uint ShortDatePattern = 0x1F,
        LongDatePattern = 0x20,
        TimePattern = 0x1003,
        DecimalSign = 0x0E,
        WithoutUserChanges = 0x80000000; // Vorgabe der Region statt der Anpassungen des Spielers

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    [StructLayout(LayoutKind.Sequential)]
    struct SystemTime
    {
        public ushort year,
            month,
            weekday,
            day,
            hour,
            minute,
            second,
            millisecond;

        public SystemTime(DateTime t)
        {
            year = (ushort)t.Year;
            month = (ushort)t.Month;
            weekday = (ushort)t.DayOfWeek;
            day = (ushort)t.Day;
            hour = (ushort)t.Hour;
            minute = (ushort)t.Minute;
            second = (ushort)t.Second;
            millisecond = 0;
        }

        public DateTime Time => new DateTime(year, month, day, hour, minute, second);
    }

    [DllImport("kernel32.dll")]
    static extern void GetSystemTimePreciseAsFileTime(out long time);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetLocaleInfoEx(string region, uint type, StringBuilder text, int size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetDateFormatEx(
        string region,
        uint flags,
        ref SystemTime time,
        string pattern,
        StringBuilder text,
        int size,
        string calendar
    );

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetTimeFormatEx(
        string region,
        uint flags,
        ref SystemTime time,
        string pattern,
        StringBuilder text,
        int size
    );

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SystemTimeToTzSpecificLocalTimeEx(
        IntPtr zone,
        ref SystemTime utc,
        out SystemTime local
    );
#endif

    /// <summary>Jetzt in UTC, so genau wie das Betriebssystem es hergibt.</summary>
    static DateTime PreciseNow()
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            GetSystemTimePreciseAsFileTime(out long time);
            return DateTime.FromFileTimeUtc(time);
        }
        catch (Exception problem) when (Missing(problem)) { }
#endif
        return DateTime.UtcNow;
    }

    /// <summary>Abstand der eingestellten Zeitzone zu UTC an diesem Zeitpunkt, mit Sommerzeit.</summary>
    static TimeSpan LocalOffset(DateTime utc)
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            var time = new SystemTime(utc);
            if (SystemTimeToTzSpecificLocalTimeEx(IntPtr.Zero, ref time, out SystemTime local))
                return local.Time - time.Time;
        }
        catch (Exception problem) when (Missing(problem)) { }
#endif
        TimeZoneInfo.ClearCachedData();
        return TimeZoneInfo.Local.GetUtcOffset(utc);
    }

    /// <summary>Ein Muster oder Zeichen der Region, bei null aus den Einstellungen des Spielers.</summary>
    static string RegionValue(string region, uint type)
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            var text = new StringBuilder(128);
            uint exact = region == null ? type : type | WithoutUserChanges;
            if (GetLocaleInfoEx(region, exact, text, text.Capacity) > 1)
                return text.ToString();
        }
        catch (Exception problem) when (Missing(problem)) { }
#endif
        CultureInfo culture = CultureOf(region);
        return type == ShortDatePattern ? culture.DateTimeFormat.ShortDatePattern
            : type == LongDatePattern ? culture.DateTimeFormat.LongDatePattern
            : type == TimePattern ? culture.DateTimeFormat.LongTimePattern
            : culture.NumberFormat.NumberDecimalSeparator;
    }

    /// <summary>Schreibt Datum oder Uhrzeit nach einem Muster, mit Namen und Kalender der Region.</summary>
    static string Speak(DateTime local, string pattern, string region, bool clockTime)
    {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        try
        {
            var text = new StringBuilder(256);
            var time = new SystemTime(local);
            int length = clockTime
                ? GetTimeFormatEx(region, 0, ref time, pattern, text, text.Capacity)
                : GetDateFormatEx(region, 0, ref time, pattern, text, text.Capacity, null);
            if (length > 1)
                return PlainSpaces(text.ToString());
        }
        catch (Exception problem) when (Missing(problem)) { }
#endif
        try
        {
            return PlainSpaces(local.ToString(pattern, CultureOf(region)));
        }
        catch (Exception problem)
            when (problem is FormatException || problem is ArgumentOutOfRangeException)
        {
            return local.ToString(
                clockTime ? "HH:mm:ss" : "yyyy-MM-dd",
                CultureInfo.InvariantCulture
            );
        }
    }

    static CultureInfo CultureOf(string region)
    {
        try
        {
            return region == null ? CultureInfo.CurrentCulture : new CultureInfo(region);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    /// <summary>Den Aufruf gibt es auf diesem System nicht.</summary>
    static bool Missing(Exception problem) =>
        problem is DllNotFoundException || problem is EntryPointNotFoundException;
}
