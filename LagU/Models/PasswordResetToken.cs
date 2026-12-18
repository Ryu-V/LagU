namespace LagU.Models;

/// A one-time password reset request. Only a SHA-256 hash of the token is stored,
/// so a leaked database cannot be used to reset anyone's password.
public class PasswordResetToken : Entity
{
    private PasswordResetToken() { }   // for EF Core

    public PasswordResetToken(int userId, string tokenHash, DateTime expiresAtUtc)
    {
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public int UserId { get; private set; }
    public string TokenHash { get; private set; } = "";
    public DateTime ExpiresAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UsedAtUtc { get; private set; }

    public bool IsUsable => UsedAtUtc == null && ExpiresAtUtc > DateTime.UtcNow;

    public void MarkUsed() => UsedAtUtc = DateTime.UtcNow;
}
