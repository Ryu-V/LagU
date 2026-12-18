using LagU.Models;

namespace LagU.Services.Abstractions;

public interface IPasswordResetService
{
    /// Creates a token and emails the link. Does nothing (silently) if the email is unknown,
    /// so callers can never be used to discover which emails are registered.
    /// buildLink receives the raw token and must return the absolute reset URL.
    Task RequestResetAsync(string email, Func<string, string> buildLink);

    /// True if the token exists, is unused and not expired.
    Task<bool> IsTokenValidAsync(string token);

    /// Sets the new password and burns the token (and any other outstanding ones for that user).
    Task<OperationResult<AppUser>> ResetPasswordAsync(string token, string newPassword);
}
