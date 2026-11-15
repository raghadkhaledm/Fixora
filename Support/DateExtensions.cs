using System.Globalization;
using System.Text;

namespace Fixora.Support;

public static class DateExtensions
{
    public static string Format(this DateTime d, string format)
    {
        var sb = new StringBuilder();
        var ci = CultureInfo.InvariantCulture;
        for (var i = 0; i < format.Length; i++)
        {
            var c = format[i];
            switch (c)
            {
                case '\\':
                    i++;
                    if (i < format.Length)
                    {
                        sb.Append(format[i]);
                    }
                    break;
                case 'd': sb.Append(d.Day.ToString("00", ci)); break;
                case 'D': sb.Append(d.ToString("ddd", ci)); break;
                case 'j': sb.Append(d.Day.ToString(ci)); break;
                case 'l': sb.Append(d.ToString("dddd", ci)); break;
                case 'N': sb.Append(d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek); break;
                case 'w': sb.Append((int)d.DayOfWeek); break;
                case 'F': sb.Append(d.ToString("MMMM", ci)); break;
                case 'm': sb.Append(d.Month.ToString("00", ci)); break;
                case 'M': sb.Append(d.ToString("MMM", ci)); break;
                case 'n': sb.Append(d.Month.ToString(ci)); break;
                case 'Y': sb.Append(d.Year.ToString("0000", ci)); break;
                case 'y': sb.Append((d.Year % 100).ToString("00", ci)); break;
                case 'a': sb.Append(d.Hour < 12 ? "am" : "pm"); break;
                case 'A': sb.Append(d.Hour < 12 ? "AM" : "PM"); break;
                case 'g': sb.Append((d.Hour % 12 == 0 ? 12 : d.Hour % 12).ToString(ci)); break;
                case 'G': sb.Append(d.Hour.ToString(ci)); break;
                case 'h': sb.Append((d.Hour % 12 == 0 ? 12 : d.Hour % 12).ToString("00", ci)); break;
                case 'H': sb.Append(d.Hour.ToString("00", ci)); break;
                case 'i': sb.Append(d.Minute.ToString("00", ci)); break;
                case 's': sb.Append(d.Second.ToString("00", ci)); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

    public static string Format(this DateTime? d, string format)
    {
        return d.HasValue ? d.Value.Format(format) : "";
    }

    public static bool IsToday(this DateTime d)
    {
        return d.Date == Clock.Now().Date;
    }

    public static bool Lt(this DateTime a, DateTime b)
    {
        return a < b;
    }

    public static bool Gt(this DateTime a, DateTime b)
    {
        return a > b;
    }

    public static DateTime StartOfWeek(this DateTime d, DayOfWeek start)
    {
        var diff = ((int)d.DayOfWeek - (int)start + 7) % 7;

        return d.Date.AddDays(-diff);
    }

    public static bool IsSameDay(this DateTime a, DateTime b)
    {
        return a.Date == b.Date;
    }

    public static DateTime StartOfDay(this DateTime d)
    {
        return d.Date;
    }

    public static DateTime EndOfDay(this DateTime d)
    {
        return d.Date.AddDays(1).AddSeconds(-1);
    }

    public static double DiffInMinutes(this DateTime a, DateTime b)
    {
        return Math.Abs((a - b).TotalMinutes);
    }

    public static double DiffInDays(this DateTime a, DateTime b)
    {
        return Math.Abs((a - b).TotalDays);
    }

    public static double DiffInSeconds(this DateTime a, DateTime b)
    {
        return Math.Abs((a - b).TotalSeconds);
    }

    public static string DiffForHumans(this DateTime d)
    {
        var span = Clock.Now() - d;
        var future = span.TotalSeconds < 0;
        var s = Math.Abs(span.TotalSeconds);
        string text;
        if (s < 60) text = "1 minute";
        else if (s < 3600) text = (int)(s / 60) + (s / 60 >= 2 ? " minutes" : " minute");
        else if (s < 86400) text = (int)(s / 3600) + (s / 3600 >= 2 ? " hours" : " hour");
        else text = (int)(s / 86400) + (s / 86400 >= 2 ? " days" : " day");
        return future ? "in " + text : text + " ago";
    }
}
