using TaskNest.Core.Enums;

namespace TaskNest.Core.Entities;

/// <summary>Şirketi (tenant) temsil eder. Tenant-scoped DEĞİLDİR.</summary>
public class Tenant : BaseEntity
{
    public string CompanyName { get; set; } = null!;
    public string Slug { get; set; } = null!;
    public TenantPlan Plan { get; set; } = TenantPlan.Free;
    public bool IsActive { get; set; } = true;
    public string TimeZone { get; set; } = "Europe/Istanbul";
    public DateTime? TrialEndsAt { get; set; }

    // Navigation
    public ICollection<User> Users { get; set; } = new List<User>();
    public ICollection<Workspace> Workspaces { get; set; } = new List<Workspace>();
}
