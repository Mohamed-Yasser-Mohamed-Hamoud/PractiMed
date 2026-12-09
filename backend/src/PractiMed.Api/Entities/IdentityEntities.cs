namespace PractiMed.Api.Entities;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<User> Users { get; set; } = new List<User>();
}

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }

    /// <summary>Rotated on password change and sign-out-everywhere, so old cookies stop working.</summary>
    public string? SecurityStamp { get; set; }
    public string? PhoneNumber { get; set; }
    public int RoleId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Role Role { get; set; } = null!;
    public ICollection<Facility> OwnedFacilities { get; set; } = new List<Facility>();
    public ICollection<UserRoleGrant> RoleGrants { get; set; } = new List<UserRoleGrant>();
}

/// <summary>
/// A second role held by an existing account. A student who adds a facility keeps the student role
/// and gains the provider one, so his profile, comments and ratings stay his own record.
/// </summary>
public class UserRoleGrant
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int RoleId { get; set; }
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    public int? GrantedByUserId { get; set; }
    public DateTime? RevokedAt { get; set; }

    public User User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}
