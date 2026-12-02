using Dwar.Identity.Api.Common;

namespace Dwar.Identity.Api.Modules.Auth.Entities;

/// <summary>
/// A one-time link to choose a new password ("forgot password", or the set-password link in the email sent when an
/// admin creates an account). Only a SHA-256 hash of the token is stored, so a database leak does not expose links.
/// </summary>
public sealed class PasswordResetToken : AuditableEntity
{
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? UsedAt { get; set; }
}
