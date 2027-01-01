using TaskManagement.Application.DTOs.Users;

namespace TaskManagement.Application.DTOs.Auth;

/// <summary>
/// A user whose identity was just verified, with the session stamp to put in their access token.
/// The stamp is derived from Identity's security stamp, which changes when the role, password or email
/// changes, so every token issued before such a change stops working.
/// </summary>
public sealed record AuthenticatedUser(UserDto User, string SessionStamp);
