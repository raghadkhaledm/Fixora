using Fixora.Data;

namespace Fixora.Support.Services;

public class ReviewService
{
    private readonly AppDbContext _db;

    public ReviewService(AppDbContext db)
    {
        _db = db;
    }

    public void Recompute(int technicianId)
    {
        var avg = _db.Reviews.Where(r => r.Technician_ID == technicianId).Average(r => (double?)r.Rating_Score);
        var tech = _db.Technicians.Find(technicianId);
        if (tech != null)
        {
            tech.Average_Rating = avg == null ? null : Php.Round(avg.Value, 1);
            _db.SaveChanges();
        }
    }
}
