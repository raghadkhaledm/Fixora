using Fixora.Models;

namespace Fixora.Support;

public static class Trade
{
    private static readonly Dictionary<string, string[]> Nouns = new()
    {
        ["Plumbing"] = new[] { "plumber", "plumbers" },
        ["Electrical"] = new[] { "electrician", "electricians" },
        ["Gas delivery"] = new[] { "gas technician", "gas technicians" },
        ["Painting"] = new[] { "painter", "painters" },
        ["Furniture assembly"] = new[] { "assembler", "assemblers" },
    };

    public static string Singular(ServiceType? t)
    {
        return t?.Type_Name != null && Nouns.TryGetValue(t.Type_Name, out var n) ? n[0] : "technician";
    }

    public static string Plural(ServiceType? t)
    {
        return t?.Type_Name != null && Nouns.TryGetValue(t.Type_Name, out var n) ? n[1] : "technicians";
    }

    public static string Count(int n, ServiceType? t)
    {
        return n + " " + (n == 1 ? Singular(t) : Plural(t));
    }
}
