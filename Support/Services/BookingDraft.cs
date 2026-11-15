using System.Text.Json;
using Fixora.Data;
using Fixora.Models;
using Fixora.Support.Http;
using Microsoft.EntityFrameworkCore;

namespace Fixora.Support.Services;

public class BookingDraft
{
    public const string KEY = "booking_draft";

    private readonly AppDbContext _db;

    public BookingDraft(AppDbContext db)
    {
        _db = db;
    }

    public Dictionary<string, JsonElement> All()
    {
        return SessionStore.Get<Dictionary<string, JsonElement>>(KEY) ?? new Dictionary<string, JsonElement>();
    }

    public Dictionary<string, object?> AllPlain()
    {
        var plain = new Dictionary<string, object?>();
        foreach (var kv in All())
        {
            plain[kv.Key] = kv.Value.ValueKind switch
            {
                JsonValueKind.Null or JsonValueKind.Undefined => null,
                JsonValueKind.String => kv.Value.GetString(),
                JsonValueKind.Number => kv.Value.TryGetInt64(out var n) ? n : kv.Value.GetDouble(),
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => kv.Value.Clone(),
            };
        }

        return plain;
    }

    public string? Get(string k, string? defaultValue = null)
    {
        var all = All();
        if (!all.TryGetValue(k, out var v) || v.ValueKind == JsonValueKind.Null || v.ValueKind == JsonValueKind.Undefined)
        {
            return defaultValue;
        }

        return v.ValueKind == JsonValueKind.String ? v.GetString() : v.ToString();
    }

    public int GetInt(string k, int defaultValue = 0)
    {
        return int.TryParse(Get(k), out var n) ? n : defaultValue;
    }

    public void Put(Dictionary<string, object?> values)
    {
        var d = All();
        foreach (var kv in values)
        {
            d[kv.Key] = JsonSerializer.SerializeToElement(kv.Value);
        }
        SessionStore.Put(KEY, d);
    }

    public void Forget(params string[] keys)
    {
        var d = All();
        foreach (var k in keys)
        {
            d.Remove(k);
        }
        SessionStore.Put(KEY, d);
    }

    public void Clear()
    {
        SessionStore.Forget(KEY);
    }

    public Models.Service? Service()
    {
        var id = GetInt("service_id");

        return id != 0 ? _db.Services.Include(s => s.Type).FirstOrDefault(s => s.Service_ID == id) : null;
    }

    public Technician? Technician()
    {
        var id = GetInt("technician_id");

        return id != 0 ? _db.Technicians.Find(id) : null;
    }

    public int Quantity()
    {
        return Math.Max(1, GetInt("quantity", 1));
    }

    public bool IsExpress()
    {
        return Get("booking_type") == "Express";
    }

    public bool HasDetails()
    {
        var t = Get("booking_type");
        if (!(t == "Express" || t == "Scheduled") || string.IsNullOrEmpty(Get("address_choice")))
        {
            return false;
        }

        return t == "Express" || (!string.IsNullOrEmpty(Get("date")) && !string.IsNullOrEmpty(Get("slot")));
    }

    public DateTime? When()
    {
        if (IsExpress())
        {
            return Clock.Now();
        }
        if (!string.IsNullOrEmpty(Get("date")) && !string.IsNullOrEmpty(Get("slot")))
        {
            return DateTime.Parse(Get("date") + " " + Get("slot"));
        }

        return null;
    }

    public (string, string, string, double, double) Address(HomeOwner o)
    {
        if (Get("address_choice") == "other" && !string.IsNullOrEmpty(Get("service_address")))
        {
            var d = Get("service_district") ?? "";
            var latLng = FixoraConfig.Current.Cities.TryGetValue(o.City, out var districts) && districts.TryGetValue(d, out var c)
                ? c
                : new[] { o.Latitude, o.Longitude };

            return (Get("service_address")!, d, o.City, latLng[0], latLng[1]);
        }

        return (o.Address, o.District, o.City, o.Latitude, o.Longitude);
    }

    public List<DraftPhoto> Photos()
    {
        var all = All();
        if (!all.TryGetValue("photos", out var el) || el.ValueKind != JsonValueKind.Array)
        {
            return new List<DraftPhoto>();
        }
        var list = JsonSerializer.Deserialize<List<DraftPhoto>>(el.GetRawText(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new List<DraftPhoto>();

        return list.Where(p => File.Exists(AppPaths.PublicPath(p.Path))).ToList();
    }
}
