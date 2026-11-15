using Fixora.Models;

namespace Fixora.Support.Services;

public class TechnicianRow
{
    public Technician Tech { get; set; } = null!;
    public double Km { get; set; }
    public int Eta { get; set; }
    public double? Rating { get; set; }
    public int Reviews { get; set; }
    public int Jobs { get; set; }
    public bool Free { get; set; }
}
