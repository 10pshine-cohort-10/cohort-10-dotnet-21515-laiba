namespace TaskManagement.Application.Constants;

/// <summary>
/// Client-facing error messages, kept generic so they never leak internal details.
/// </summary>
public static class ErrorMessages
{
    public const string InvalidCredentials = "Invalid email or password.";
    public const string EmailNotQueued = "The email could not be sent right now. Try again in a few minutes.";
    public const string DuplicateEmail = "An account with this email already exists.";
    public const string InvalidRole = "Role must be Admin or User.";

    public const string AdminOnly = "Only an Admin can perform this action.";
    public const string CategoryNotFound = "The selected category does not exist.";
    public const string AssigneeNotAssignable = "Tasks can only be assigned to an existing user with the User role.";
    public const string TaskChangedConcurrently =
        "The task was reassigned or deleted by someone else at the same time. Reload it and try again.";
    public const string DueDateInPast = "The due date cannot be in the past.";
    public const string InvalidPriority = "Priority must be Low, Medium or High.";
    public const string InvalidStatus = "Status must be Pending, InProgress or Completed.";

    public const string LastAdmin =
        "This is the only Admin account. Promote another user to Admin before changing this role.";
    public const string ConcurrentRoleChange =
        "The role was changed by someone else at the same time. Reload the list and try again.";
    public const string UserNotFound = "The user does not exist.";
    public const string ConcurrentAccountChange =
        "The account was changed at the same time by another request. Reload and try again.";

    public const string InvalidPhoneNumber =
        "Enter a phone number with 7 to 32 digits, spaces, dashes or brackets, optionally starting with +.";
    public const string IncorrectPassword = "The current password is incorrect.";
    public const string SameEmail = "This is already your email address.";
    public const string InvalidOrExpiredLink =
        "This link is invalid or has expired. Request a new one.";

    public const string AvatarTooLarge = "The picture must be 2 MB or smaller.";
    public const string AvatarUnsupported = "The picture must be a PNG, JPEG or WebP image.";
    public const string AvatarTypeMismatch = "The file's content does not match its declared type.";
    public const string AvatarDimensions = "The picture must be between 64 and 4096 pixels wide and tall.";
}
