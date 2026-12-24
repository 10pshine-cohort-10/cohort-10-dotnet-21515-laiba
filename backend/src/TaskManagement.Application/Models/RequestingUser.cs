namespace TaskManagement.Application.Models;

/// <summary>
/// The authenticated caller, built from the validated access token (never from request data).
/// </summary>
public sealed record RequestingUser
{
    // An explicit constructor instead of a positional record, which would also generate a public Deconstruct
    // with out parameters that nothing uses.
    public RequestingUser(Guid userId, bool isAdmin)
    {
        UserId = userId;
        IsAdmin = isAdmin;
    }

    public Guid UserId { get; }

    public bool IsAdmin { get; }

    /// <summary>
    /// The assignee every task query must be restricted to: <c>null</c> (no restriction) for an Admin,
    /// otherwise the caller's own id.
    /// </summary>
    public Guid? TaskScope => IsAdmin ? null : UserId;
}
