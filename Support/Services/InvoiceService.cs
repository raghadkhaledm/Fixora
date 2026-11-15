using System.Text.Encodings.Web;
using System.Text.Json;
using Fixora.Data;
using Fixora.Models;

namespace Fixora.Support.Services;

public class InvoiceService
{
    private readonly AppDbContext _db;
    private readonly SmsService _sms;

    public InvoiceService(AppDbContext db, SmsService sms)
    {
        _db = db;
        _sms = sms;
    }

    public Invoice Issue(Booking b, string title, string? notes, List<MaterialItem> materials)
    {
        var items = new List<MaterialItem>();
        var mat = 0.0;
        foreach (var m in materials)
        {
            var qty = m.Qty;
            var amount = Php.Round(m.Amount, 2);
            items.Add(new MaterialItem { Name = m.Name.Trim(), Qty = qty, Amount = amount });
            mat += qty * amount;
        }
        var labor = b.LaborTotal();
        var fee = b.FeeTotal();
        var express = b.ExpressFee();
        var inv = new Invoice
        {
            Booking_ID = b.Booking_ID,
            Labor_Cost = labor,
            Material_Cost = Php.Round(mat, 2),
            Service_Commission_Fee = fee,
            Express_Fee = express,
            Total_Amount = Php.Round(labor + mat + fee + express, 2),
            Payment_Status = "Unpaid",
            Job_Title = title.Trim(),
            Work_Notes = !string.IsNullOrEmpty(notes) ? notes.Trim() : null,
            Material_Items = items.Count > 0
                ? JsonSerializer.Serialize(items, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping })
                : null,
            Points_Discount = 0,
            Issued_At = Clock.Now(),
            OTP_Attempts = 0,
        };
        _db.Invoices.Add(inv);
        _db.SaveChanges();
        inv.Booking = b;
        _sms.SendQuiet(b.Homeowner!.Phone_Number, $"Fixora: {b.Technician!.First_Name} sent invoice {inv.Ref} · SAR " + Php.NumberFormat(inv.Total_Amount, 2) + ". Pay online or in cash in the app.");

        return inv;
    }
}
