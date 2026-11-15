using Fixora.Models;
using Fixora.Models.Concerns;
using Microsoft.AspNetCore.Http;
using System.Text.RegularExpressions;

namespace Fixora.Support;

public static class Fx
{
    public static string BookingRef(Booking? b)
    {
        if (b == null)
        {
            return "";
        }

        return "FX-" + b.Created_At.Format("y") + "-" + Php.StrPadLeft(b.Booking_ID.ToString(), 5, "0");
    }

    public static string InvoiceRef(object? value)
    {
        var b = value as Booking;
        if (b == null)
        {
            return "";
        }

        return "INV-" + b.Created_At.Format("y") + "-" + Php.StrPadLeft(b.Booking_ID.ToString(), 5, "0");
    }

    public static string Money(object? n)
    {
        return Php.NumberFormat(Fixora.Support.Views.Blade.ToDouble(n), 2);
    }

    public static double Commission(double labor, double? rate = null)
    {
        return Php.Round(labor * (rate ?? FixoraConfig.Current.CommissionRate) / 100, 2);
    }

    public static string Rate(object? rate = null)
    {
        return Amt(rate ?? FixoraConfig.Current.CommissionRate) + "%";
    }

    public static string Amt(object? value)
    {
        var n = Fixora.Support.Views.Blade.ToDouble(value);

        return Php.Fmod(n, 1.0) == 0.0 ? Php.NumberFormat(n, 0) : Php.NumberFormat(n, 2);
    }

    public static string Pts(object? n)
    {
        return Php.NumberFormat(Fixora.Support.Views.Blade.ToInt(n), 0);
    }

    public static string Stars(object? value)
    {
        var n = Math.Max(0, Math.Min(5, Fixora.Support.Views.Blade.ToInt(value)));

        return new string('★', n) + (n < 5 ? "<span style=\"color:var(--indigo-200)\">" + new string('★', 5 - n) + "</span>" : "");
    }

    public static string ShortName(object? person)
    {
        var p = person as FixoraAccount;

        return p != null
            ? p.First_Name + " " + Php.MbSubstr(Regex.Replace(p.Last_Name ?? "", "^Al-", "", RegexOptions.IgnoreCase), 0, 1) + "."
            : "Homeowner";
    }

    public static string Url(object? value)
    {
        var path = value?.ToString();
        if (string.IsNullOrEmpty(path))
        {
            return "";
        }

        return path.StartsWith("http://") || path.StartsWith("https://") ? path : AppPaths.Asset(path);
    }

    public static string TagClass(object? value)
    {
        var status = value?.ToString();

        return status switch
        {
            "Accepted" or "On the way" or "In progress" or "Arrived" => "blue",
            "Completed" or "Paid" or "Verified" or "Resolved" or "Earned" => "green",
            "Rejected" or "Failed" => "red",
            "Cancelled" or "Reversed" => "grey",
            "Refunded" or "Partially Refunded" or "Redeemed" => "indigo",
            _ => "",
        };
    }

    public static string SaveUpload(IFormFile file, string folder, string? baseName = null)
    {
        var ext = Path.GetExtension(file.FileName).TrimStart('.').ToLowerInvariant();
        if (ext == "")
        {
            ext = "bin";
        }
        var name = (baseName != null ? baseName + "-" : "") + Guid.NewGuid() + "." + ext;
        var dir = AppPaths.PublicPath("uploads/" + folder.Trim('/'));
        Directory.CreateDirectory(dir);
        using (var stream = new FileStream(Path.Combine(dir, name), FileMode.Create))
        {
            file.CopyTo(stream);
        }

        return "uploads/" + folder.Trim('/') + "/" + name;
    }

    public static void DeleteUpload(string? path)
    {
        if (!string.IsNullOrEmpty(path) && !(path.StartsWith("http://") || path.StartsWith("https://")) && path.StartsWith("uploads/"))
        {
            var full = AppPaths.PublicPath(path);
            if (File.Exists(full))
            {
                File.Delete(full);
            }
        }
    }

    public static string Whatsapp(object? value = null)
    {
        var text = Fixora.Support.Views.Blade.ToStr(value);
        return "https://wa.me/" + FixoraConfig.Current.Whatsapp + (text != "" ? "?text=" + Php.RawUrlEncode(text) : "");
    }

    public static int[]? BestTier(object? value)
    {
        var balance = Fixora.Support.Views.Blade.ToInt(value);
        int[]? best = null;
        foreach (var tier in FixoraConfig.Current.Tiers)
        {
            if (balance >= tier.Key)
            {
                best = new[] { tier.Key, tier.Value };
            }
        }

        return best;
    }

    public static int[]? NextTier(object? value)
    {
        var balance = Fixora.Support.Views.Blade.ToInt(value);
        foreach (var tier in FixoraConfig.Current.Tiers)
        {
            if (balance < tier.Key)
            {
                return new[] { tier.Key, tier.Value, tier.Key - balance };
            }
        }

        return null;
    }

    public static string Level(object? value)
    {
        var balance = Fixora.Support.Views.Blade.ToInt(value);
        var lvl = "Member";
        foreach (var level in FixoraConfig.Current.Levels)
        {
            if (balance >= level.Value)
            {
                lvl = level.Key;
            }
        }

        return lvl;
    }

    public static double Km(double lat1, double lng1, double lat2, double lng2)
    {
        var r = 6371.0;
        var dLat = Php.Deg2rad(lat2 - lat1);
        var dLng = Php.Deg2rad(lng2 - lng1);
        var a = Math.Pow(Math.Sin(dLat / 2), 2) + Math.Cos(Php.Deg2rad(lat1)) * Math.Cos(Php.Deg2rad(lat2)) * Math.Pow(Math.Sin(dLng / 2), 2);

        return r * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    public static int Eta(double km)
    {
        return (int)Php.Round(11.5 + 6.45 * Php.Round(km, 1));
    }
}
