namespace TaskManagement.Application.DTOs.Profile;

/// <summary>
/// A stored profile picture to send back, with the content type matching its verified format.
/// </summary>
public sealed record AvatarFile(Stream Content, string ContentType);
