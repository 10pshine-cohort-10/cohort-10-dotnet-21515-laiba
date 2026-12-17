namespace TaskManagement.Application.Models;

/// <summary>
/// The authenticated caller, built from the validated access token (never from request data).
/// </summary>
public sealed record RequestingUser(Guid UserId, bool IsAdmin)
{
    /// <summary>
    /// The assignee every task query must be restricted to: <c>null</c> (no restriction) for an Admin,
    /// otherwise the caller's own id.
    /// </summary>
    public Guid? TaskScope => IsAdmin ? null : UserId;
}
