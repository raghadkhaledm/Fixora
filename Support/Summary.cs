using Fixora.Models;
using Fixora.Support.Services;

namespace Fixora.Support;

public static class Summary
{
    public static SummaryData FromDraft(BookingDraft d, HomeOwner o, SummaryExtra? extra = null)
    {
        extra ??= new SummaryExtra();
        var svc = extra.Service ?? d.Service();
        var qty = extra.Qty ?? d.Quantity();
        var type = extra.Type ?? d.Get("booking_type");
        var photos = d.Photos().Count;
        var bad = extra.BadPhotos;
        var tech = d.Technician();

        string? when = null;
        if (type == "Express")
        {
            when = "Today, " + Clock.Now().Format("D j M") + " · ASAP";
        }
        else if (type == "Scheduled" && !string.IsNullOrEmpty(d.Get("date")) && !string.IsNullOrEmpty(d.Get("slot")))
        {
            when = DateTime.Parse(d.Get("date")!).Format("D j M") + " · " + Support.Http.Current.Service<SlotService>().Label(d.Get("slot")!);
        }
        string? addr = null;
        if (d.Get("address_choice") == "saved")
        {
            addr = o.Address + ", " + o.District;
        }
        else if (d.Get("address_choice") == "other" && !string.IsNullOrEmpty(d.Get("service_address")))
        {
            addr = d.Get("service_address") + ", " + d.Get("service_district");
        }
        string? photoLabel = null;
        if (photos > 0 || bad > 0)
        {
            photoLabel = bad > 0
                ? $"{photos} " + (photos == 1 ? "photo" : "photos") + $" · {bad} failed"
                : $"{photos} " + (photos == 1 ? "photo" : "photos") + " attached";
        }

        var labor = svc != null ? Php.Round(svc.Price * qty, 2) : 0;
        var fee = svc != null ? svc.CommissionOn(labor) : 0.0;
        var express = type == "Express" ? FixoraConfig.Current.ExpressFee : 0;

        var data = new SummaryData
        {
            Tag = new[] { "Draft", "grey" },
            TypeIcon = svc?.Type?.Icon_Class ?? "bi-droplet-half",
            Service = svc != null ? svc.Service_Name + " × " + qty : null,
            TypeLabel = type == "Express" ? "Express · now" : (type == "Scheduled" ? "Scheduled" : null),
            TypeRowIcon = type == "Express" ? "bi-lightning-charge" : "bi-calendar3",
            When = when,
            Address = addr,
            Photos = photoLabel,
            Technician = tech != null ? tech.Name + (tech.Average_Rating.HasValue ? " · ★ " + Php.NumberFormat(tech.Average_Rating.Value, 1) : "") : null,
        };

        if (svc != null)
        {
            var lines = new List<List<object?>> { new List<object?> { svc.Service_Name + " × " + qty, labor } };
            if (type == "Express")
            {
                lines.Add(new List<object?> { "Express dispatch fee", express });
            }
            lines.Add(new List<object?> { "Fixora commission (" + Fx.Rate(svc.Commission_Rate) + ")", fee });
            data.Est = new SummaryEstimate
            {
                Lines = lines,
                TotLabel = !string.IsNullOrEmpty(type) ? "Estimated total<br>before materials" : "From, before<br>express fee",
                Total = Php.Round(labor + fee + express, 2),
            };
        }

        return data;
    }

    public static SummaryData FromBooking(Booking b, bool showTech = true)
    {
        var line = b.Item();
        var svc = line?.Service;
        var photos = b.Photos().Count;
        var tech = b.Technician;

        var lines = new List<List<object?>>
        {
            new List<object?> { (svc?.Service_Name ?? "Service") + " × " + (line?.Quantity ?? 1), b.LaborTotal() },
        };
        if (b.IsExpress())
        {
            lines.Add(new List<object?> { "Express dispatch fee", b.ExpressFee() });
        }
        lines.Add(new List<object?> { "Fixora commission (" + Fx.Rate(svc?.Commission_Rate) + ")", b.FeeTotal() });

        return new SummaryData
        {
            Tag = new[] { b.StatusLabel(), Fx.TagClass(b.StatusLabel()) },
            TypeIcon = svc?.Type?.Icon_Class ?? "bi-droplet-half",
            Service = svc != null ? svc.Service_Name + " × " + line!.Quantity : null,
            TypeLabel = b.IsExpress() ? "Express · now" : "Scheduled",
            TypeRowIcon = b.IsExpress() ? "bi-lightning-charge" : "bi-calendar3",
            When = b.IsExpress()
                ? (b.Created_At.IsToday() ? "Today, " : "") + b.Created_At.Format("D j M") + " · ASAP"
                : b.Scheduled_Date_Time.Format("D j M") + " · " + b.Scheduled_Date_Time.Format("H:i") + " – " + b.Scheduled_Date_Time.AddHours(2).Format("H:i"),
            Address = b.AddressShort(),
            Photos = photos > 0 ? photos + " " + (photos == 1 ? "photo" : "photos") + " attached" : null,
            Technician = showTech && tech != null ? tech.Name + (tech.Average_Rating.HasValue ? " · ★ " + Php.NumberFormat(tech.Average_Rating.Value, 1) : "") : null,
            Est = new SummaryEstimate
            {
                Lines = lines,
                TotLabel = "Estimated total<br>before materials",
                Total = b.Estimate(),
            },
        };
    }
}
