namespace Fixora.Support;

public class FixoraConfig
{
    public static FixoraConfig Current { get; set; } = new();

    private static List<string> KeyOrder(string file, params string[] path)
    {
        var keys = new List<string>();
        if (!File.Exists(file))
        {
            return keys;
        }
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(file));
        var node = doc.RootElement;
        foreach (var segment in path)
        {
            if (node.ValueKind != System.Text.Json.JsonValueKind.Object || !node.TryGetProperty(segment, out node))
            {
                return keys;
            }
        }
        if (node.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            keys.AddRange(node.EnumerateObject().Select(p => p.Name));
        }

        return keys;
    }

    private static void KeepFileOrder(FixoraConfig loaded, string file)
    {
        var cityOrder = KeyOrder(file, "Fixora", "Cities");
        if (cityOrder.Count > 0)
        {
            var cities = new Dictionary<string, Dictionary<string, double[]>>();
            foreach (var city in cityOrder.Where(loaded.Cities.ContainsKey))
            {
                var districts = new Dictionary<string, double[]>();
                foreach (var d in KeyOrder(file, "Fixora", "Cities", city).Where(loaded.Cities[city].ContainsKey))
                {
                    districts[d] = loaded.Cities[city][d];
                }
                cities[city] = districts;
            }
            loaded.Cities = cities;
        }
        var levelOrder = KeyOrder(file, "Fixora", "Levels");
        if (levelOrder.Count > 0)
        {
            loaded.Levels = levelOrder.Where(loaded.Levels.ContainsKey).ToDictionary(k => k, k => loaded.Levels[k]);
        }
        loaded.Tiers = loaded.Tiers.OrderBy(t => t.Key).ToDictionary(t => t.Key, t => t.Value);
    }

    public static void Load(Microsoft.Extensions.Configuration.IConfigurationSection section, string contentRoot)
    {
        var defaults = new FixoraConfig();
        var loaded = new FixoraConfig
        {
            Slots = new(),
            ProblemTypes = new(),
            Categories = new(),
            Units = new(),
            AvaOwner = new(),
            AvaTech = new(),
            Tiers = new(),
            Levels = new(),
            Cities = new(),
        };
        section.Bind(loaded);
        if (loaded.Slots.Count == 0) loaded.Slots = defaults.Slots;
        if (loaded.ProblemTypes.Count == 0) loaded.ProblemTypes = defaults.ProblemTypes;
        if (loaded.Categories.Count == 0) loaded.Categories = defaults.Categories;
        if (loaded.Units.Count == 0) loaded.Units = defaults.Units;
        if (loaded.AvaOwner.Count == 0) loaded.AvaOwner = defaults.AvaOwner;
        if (loaded.AvaTech.Count == 0) loaded.AvaTech = defaults.AvaTech;
        if (loaded.Tiers.Count == 0) loaded.Tiers = defaults.Tiers;
        if (loaded.Levels.Count == 0) loaded.Levels = defaults.Levels;
        if (loaded.Cities.Count == 0) loaded.Cities = defaults.Cities;
        KeepFileOrder(loaded, Path.Combine(contentRoot, "appsettings.json"));
        Current = loaded;
    }

    public string? Now { get; set; }
    public string Whatsapp { get; set; } = "966500000000";
    public string SmsDriver { get; set; } = "log";
    public bool SmsToast { get; set; } = true;
    public string PaymentGateway { get; set; } = "fake";

    public double CommissionRate { get; set; } = 10;
    public double ExpressFee { get; set; } = 10;

    public Dictionary<int, int> Tiers { get; set; } = new()
    {
        [500] = 25,
        [1000] = 50,
        [2000] = 100,
    };

    public Dictionary<string, int> Levels { get; set; } = new()
    {
        ["Member"] = 0,
        ["Silver"] = 500,
        ["Gold"] = 1000,
    };

    public List<string> Slots { get; set; } = new() { "08:00", "10:00", "12:00", "14:00", "17:00", "19:00" };
    public int DaysAhead { get; set; } = 30;

    public int LoginCodeMinutes { get; set; } = 5;
    public int VerifyCodeMinutes { get; set; } = 10;
    public int VerifyResendSeconds { get; set; } = 60;
    public int VerifyMaxTries { get; set; } = 5;
    public int CashOtpMinutes { get; set; } = 10;
    public int CashOtpAttempts { get; set; } = 3;
    public int LoginMaxAttempts { get; set; } = 3;
    public int LoginPauseMinutes { get; set; } = 15;

    public int DisputeDays { get; set; } = 14;

    public List<string> ProblemTypes { get; set; } = new()
    {
        "Problem came back",
        "Charged more than agreed",
        "Damage to my home",
        "Technician behavior",
        "Other",
    };

    public List<string> Categories { get; set; } = new() { "Repair", "Installation", "Inspection", "Delivery", "Assembly", "Painting" };
    public List<string> Units { get; set; } = new() { "job", "hr", "cylinder", "room" };

    public Dictionary<string, Dictionary<string, double[]>> Cities { get; set; } = new()
    {
        ["Riyadh"] = new()
        {
            ["Al Olaya"] = new[] { 24.6905, 46.6842 },
            ["Al Sulimaniyah"] = new[] { 24.7071, 46.7008 },
            ["Al Wurud"] = new[] { 24.7244, 46.6761 },
            ["Al Malqa"] = new[] { 24.8090, 46.6141 },
            ["Hittin"] = new[] { 24.7600, 46.6020 },
            ["Al Yasmin"] = new[] { 24.8270, 46.6400 },
            ["Al Narjis"] = new[] { 24.8490, 46.6600 },
            ["Al Nakheel"] = new[] { 24.7440, 46.6430 },
            ["Al Rahmaniyah"] = new[] { 24.7090, 46.6560 },
            ["Al Muruj"] = new[] { 24.7520, 46.6650 },
            ["Al Malaz"] = new[] { 24.6650, 46.7280 },
        },
        ["Jeddah"] = new()
        {
            ["Al Rawdah"] = new[] { 21.5612, 39.1511 },
            ["Al Zahra"] = new[] { 21.5850, 39.1380 },
            ["Al Salamah"] = new[] { 21.5900, 39.1550 },
            ["Al Andalus"] = new[] { 21.5400, 39.1500 },
            ["Al Shati"] = new[] { 21.5950, 39.1100 },
            ["Al Hamra"] = new[] { 21.5300, 39.1650 },
        },
        ["Dammam"] = new()
        {
            ["Al Faisaliyah"] = new[] { 26.4108, 50.0693 },
            ["Al Shati"] = new[] { 26.4600, 50.1050 },
            ["Al Mazruiyah"] = new[] { 26.4300, 50.0950 },
            ["Al Noor"] = new[] { 26.4050, 50.0450 },
            ["Al Rakah"] = new[] { 26.3550, 50.1900 },
        },
    };

    public List<string[]> AvaOwner { get; set; } = new()
    {
        new[] { "#FFD9A0", "var(--indigo)" },
        new[] { "#D8D1F2", "var(--indigo)" },
        new[] { "#C9EEDD", "var(--indigo)" },
        new[] { "#BFE0F7", "var(--indigo)" },
        new[] { "#FFE3D6", "var(--indigo)" },
    };

    public List<string[]> AvaTech { get; set; } = new()
    {
        new[] { "var(--indigo-700)", "#fff" },
        new[] { "var(--blue)", "#fff" },
        new[] { "var(--indigo)", "#fff" },
        new[] { "#C8502E", "#fff" },
        new[] { "var(--orange)", "var(--indigo-950)" },
        new[] { "#1E8E62", "#fff" },
    };
}
