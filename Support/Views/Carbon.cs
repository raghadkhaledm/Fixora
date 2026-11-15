namespace Fixora.Support.Views;

public class Carbon : IComparable<Carbon>
{
    public DateTime Value { get; }

    public Carbon(DateTime value)
    {
        Value = value;
    }

    public override string ToString()
    {
        return Value.Format("Y-m-d H:i:s");
    }

    public string Format(string format) => Value.Format(format);

    public bool IsToday() => Value.Date == Clock.Now().Date;

    public bool IsPast() => Value < Clock.Now();

    public bool IsFuture() => Value > Clock.Now();

    public bool Lt(object? other) => Value < Of(other).Value;

    public bool Lte(object? other) => Value <= Of(other).Value;

    public bool Gt(object? other) => Value > Of(other).Value;

    public bool Gte(object? other) => Value >= Of(other).Value;

    public bool BetweenIncluded(object? a, object? b) => Value >= Of(a).Value && Value <= Of(b).Value;

    public bool IsSameDay(object? other) => Value.Date == Of(other).Value.Date;

    public Carbon Copy() => new Carbon(Value);

    public Carbon AddHours(double n) => new Carbon(Value.AddHours(n));

    public Carbon AddDays(double n) => new Carbon(Value.AddDays(n));

    public Carbon AddMinutes(double n) => new Carbon(Value.AddMinutes(n));

    public Carbon AddDay() => new Carbon(Value.AddDays(1));

    public Carbon SubDay() => new Carbon(Value.AddDays(-1));

    public Carbon AddMonth() => new Carbon(Value.AddMonths(1));

    public Carbon SubMonth() => new Carbon(Value.AddMonths(-1));

    public Carbon AddWeek() => new Carbon(Value.AddDays(7));

    public Carbon SubWeek() => new Carbon(Value.AddDays(-7));

    public Carbon AddMonths(int n) => new Carbon(Value.AddMonths(n));

    public Carbon SubHours(double n) => new Carbon(Value.AddHours(-n));

    public Carbon SubDays(double n) => new Carbon(Value.AddDays(-n));

    public Carbon SubMinutes(double n) => new Carbon(Value.AddMinutes(-n));

    public Carbon SubMonths(int n) => new Carbon(Value.AddMonths(-n));

    public Carbon StartOfDay() => new Carbon(Value.Date);

    public Carbon EndOfDay() => new Carbon(Value.Date.AddDays(1).AddSeconds(-1));

    public Carbon StartOfWeek(object? start = null)
    {
        var day = start is DayOfWeek d ? d : DayOfWeek.Monday;

        return new Carbon(Value.StartOfWeek(day));
    }

    public Carbon StartOfMonth() => new Carbon(new DateTime(Value.Year, Value.Month, 1));

    public Carbon EndOfMonth() => new Carbon(new DateTime(Value.Year, Value.Month, 1).AddMonths(1).AddSeconds(-1));

    public double DiffInMinutes(object? other, bool absolute = true) => Signed(Value, Of(other).Value, 60.0, absolute);

    public double DiffInDays(object? other, bool absolute = true) => Signed(Value, Of(other).Value, 86400.0, absolute);

    public double DiffInSeconds(object? other, bool absolute = true) => Signed(Value, Of(other).Value, 1.0, absolute);

    private static double Signed(DateTime from, DateTime to, double unit, bool absolute)
    {
        var diff = (to - from).TotalSeconds / unit;

        return absolute ? Math.Abs(diff) : diff;
    }

    public string DiffForHumans() => Value.DiffForHumans();

    public string ToDateString() => Value.Format("Y-m-d");

    public string ToDateTimeString() => Value.Format("Y-m-d H:i:s");

    public long Timestamp() => new DateTimeOffset(Value).ToUnixTimeSeconds();

    public int Day => Value.Day;

    public int Month => Value.Month;

    public int Year => Value.Year;

    public int Hour => Value.Hour;

    public int Minute => Value.Minute;

    public int CompareTo(Carbon? other) => other == null ? 1 : Value.CompareTo(other.Value);

    public static Carbon Of(object? value)
    {
        return value switch
        {
            Carbon c => c,
            DateTime d => new Carbon(d),
            string s => new Carbon(DateTime.Parse(s, System.Globalization.CultureInfo.InvariantCulture)),
            _ => new Carbon(Clock.Now()),
        };
    }
}
