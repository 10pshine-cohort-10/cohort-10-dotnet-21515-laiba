namespace TaskManagement.Application.DTOs.Email;

/// <summary>
/// One email to send. <see cref="HtmlBody"/> must already be HTML-encoded where it contains user input.
/// </summary>
public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);
