namespace PractiMed.Api.Entities;

/// <summary>
/// A code sent to an email address for something other than opening a new account: choosing a new
/// password, or proving the mailbox before the account is deleted. One row per account and purpose,
/// rewritten each time a new code is issued, so an old code never works twice.
/// </summary>
public class EmailCodeRequest
{
    public const string PasswordReset = "password-reset";
    public const string AccountDelete = "account-delete";

    public int Id { get; set; }
    public int UserId { get; set; }
    public string Purpose { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? SentAt { get; set; }
    public int Attempts { get; set; }
    public DateTime? LastAttemptAt { get; set; }
    public DateTime? UsedAt { get; set; }

    public User User { get; set; } = null!;
}

/// <summary>
/// Wrong-password counting per account. The per-IP limit protects the server; this protects the
/// person, because a whole mobile carrier can share one address and one attacker would lock out
/// everyone behind it.
/// </summary>
public class LoginThrottle
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int FailedCount { get; set; }
    public DateTime WindowStartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastFailedAt { get; set; }
    public DateTime? LockedUntil { get; set; }

    public User User { get; set; } = null!;
}
