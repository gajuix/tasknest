namespace TaskNest.Core.Constants;

/// <summary>Tenant seviyesi roller. JWT claim'e yazılır.</summary>
public static class TenantRoles
{
    public const string Owner = "Owner";
    public const string Admin = "Admin";
    public const string Member = "Member";
}
