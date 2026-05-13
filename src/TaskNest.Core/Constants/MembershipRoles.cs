namespace TaskNest.Core.Constants;

/// <summary>Workspace ve Project üyelik rolleri. JWT'ye yazılmaz, per-request kontrol edilir.</summary>
public static class MembershipRoles
{
    public const string Admin = "Admin";
    public const string Member = "Member";
    public const string Viewer = "Viewer";
}
