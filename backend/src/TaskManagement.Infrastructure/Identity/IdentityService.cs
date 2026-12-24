using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Common;
using TaskManagement.Application.DTOs.Profile;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Infrastructure.Identity;

public sealed class IdentityService : IIdentityService
{
    private const string PasswordErrorCodePrefix = "Password";

    // Hash of a random value that nobody knows, used to spend the same time on unknown emails.
    private static readonly string DummyPasswordHash =
        new PasswordHasher<ApplicationUser>().HashPassword(new ApplicationUser(), Guid.NewGuid().ToString());

    private static readonly string[] DuplicateErrorCodes =
    [
        nameof(IdentityErrorDescriber.DuplicateEmail),
        nameof(IdentityErrorDescriber.DuplicateUserName),
    ];

    private static readonly string InvalidTokenCode = nameof(IdentityErrorDescriber.InvalidToken);
    private static readonly string ConcurrencyFailureCode = nameof(IdentityErrorDescriber.ConcurrencyFailure);
    private static readonly string PasswordMismatchCode = nameof(IdentityErrorDescriber.PasswordMismatch);

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly AppDbContext _context;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<IdentityService> _logger;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        AppDbContext context,
        TimeProvider timeProvider,
        ILogger<IdentityService> logger)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(roleManager);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var normalizedEmail = _userManager.NormalizeEmail(email);

        return await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.NormalizedEmail == normalizedEmail, cancellationToken);
    }

    public async Task<UserDto> CreateUserAsync(
        string name,
        string email,
        string password,
        string role,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);
        ArgumentNullException.ThrowIfNull(role);

        var user = new ApplicationUser
        {
            Name = name,
            Email = email,
            UserName = email,
            CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
        };

        // Creating the user and assigning the role are two saves; keep them atomic.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        IdentityResult createResult;
        try
        {
            createResult = await _userManager.CreateAsync(user, password);
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException(ErrorMessages.DuplicateEmail);
        }

        if (!createResult.Succeeded)
        {
            ThrowForFailedCreate(createResult);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Assigning role '{role}' failed: {string.Join(", ", roleResult.Errors.Select(e => e.Code))}.");
        }

        await transaction.CommitAsync(cancellationToken);

        return new UserDto(user.Id, user.Name, email, role);
    }

    public async Task<AuthenticatedUser?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);
        ArgumentNullException.ThrowIfNull(password);

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
        {
            // Without this check a fast response would reveal that the email is not registered.
            _userManager.PasswordHasher.VerifyHashedPassword(new ApplicationUser(), DummyPasswordHash, password);
            return null;
        }

        if (!await _userManager.CheckPasswordAsync(user, password))
        {
            return null;
        }

        return await AuthenticateAsync(user, cancellationToken);
    }

    public async Task<bool> IsSessionValidAsync(Guid userId, string sessionStamp, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sessionStamp);

        var user = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new { u.SecurityStamp })
            .SingleOrDefaultAsync(cancellationToken);

        return user is not null && SessionStamps.Matches(user.SecurityStamp, sessionStamp);
    }

    public async Task<UserDto?> GetUserByIdAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserDto(
                u.Id,
                u.Name,
                u.Email ?? string.Empty,
                _context.UserRoles.Any(ur =>
                    ur.UserId == u.Id
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin))
                        ? Roles.Admin
                        : Roles.User,
                AvatarRules.UrlFor(u.AvatarFileName)))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>?> GetUserRolesAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!await _context.Users.AsNoTracking().AnyAsync(u => u.Id == userId, cancellationToken))
        {
            return null;
        }

        return await _context.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Join(_context.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name!)
            .ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<UserSummaryDto>> GetUsersAsync(
        int page,
        int pageSize,
        string? role,
        string? search,
        CancellationToken cancellationToken)
    {
        // Same rule as GetUserByIdAsync: a user is an Admin if they have the Admin role, otherwise a User.
        var users = _context.Users
            .AsNoTracking()
            .Select(u => new
            {
                User = u,
                IsAdmin = _context.UserRoles.Any(ur =>
                    ur.UserId == u.Id
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin)),
            });

        if (role is not null)
        {
            var admins = role == Roles.Admin;
            users = users.Where(u => u.IsAdmin == admins);
        }

        if (search is not null)
        {
            // Upper-cased on both sides so the match ignores case on every database; the normalized email
            // is already upper case.
            var term = search.ToUpperInvariant();
            users = users.Where(u =>
                u.User.Name.ToUpper().Contains(term) || u.User.NormalizedEmail!.Contains(term));
        }

        var totalCount = await users.CountAsync(cancellationToken);

        var items = await users
            .OrderBy(u => u.User.Name)
            .ThenBy(u => u.User.Email)
            .ThenBy(u => u.User.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserSummaryDto(
                u.User.Id,
                u.User.Name,
                u.User.Email ?? string.Empty,
                u.IsAdmin ? Roles.Admin : Roles.User,
                AvatarRules.UrlFor(u.User.AvatarFileName)))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserSummaryDto>(items, page, pageSize, totalCount);
    }

    public async Task<RoleChange> ChangeRoleAsync(Guid userId, string role, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(role);

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        var user = await FindUserAsync(userId);
        var previousRole = await _userManager.IsInRoleAsync(user, Roles.Admin) ? Roles.Admin : Roles.User;
        if (previousRole == role)
        {
            return new RoleChange(ToSummary(user, role), previousRole);
        }

        // Every change of Admin membership first renews the Admin role's concurrency stamp. Two changes that
        // overlap both read the same stamp, so the second one's update fails and it is rejected: two Admins
        // can never demote each other at the same time and leave the system without one.
        var adminRole = await _roleManager.FindByNameAsync(Roles.Admin)
            ?? throw new InvalidOperationException($"The '{Roles.Admin}' role does not exist.");
        EnsureRoleStepSucceeded(await _roleManager.UpdateAsync(adminRole), "Locking the Admin role");

        if (previousRole == Roles.Admin)
        {
            var adminCount = await _context.UserRoles.CountAsync(ur => ur.RoleId == adminRole.Id, cancellationToken);
            if (adminCount <= 1)
            {
                throw new ConflictException(ErrorMessages.LastAdmin);
            }
        }

        // A user has exactly one role: take the old one away and give the new one.
        foreach (var current in await _userManager.GetRolesAsync(user))
        {
            EnsureRoleStepSucceeded(await _userManager.RemoveFromRoleAsync(user, current), "Removing the old role");
        }

        EnsureRoleStepSucceeded(await _userManager.AddToRoleAsync(user, role), "Adding the new role");

        // Ends every session issued with the old role; the user's next sign-in carries the new one.
        EnsureRoleStepSucceeded(await _userManager.UpdateSecurityStampAsync(user), "Ending the user's sessions");

        await transaction.CommitAsync(cancellationToken);

        return new RoleChange(ToSummary(user, role), previousRole);
    }

    public async Task<ProfileDto?> GetProfileAsync(Guid userId, CancellationToken cancellationToken)
    {
        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new ProfileDto(
                u.Id,
                u.Name,
                u.Email ?? string.Empty,
                _context.UserRoles.Any(ur =>
                    ur.UserId == u.Id
                    && _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == Roles.Admin))
                        ? Roles.Admin
                        : Roles.User,
                u.Bio,
                u.PhoneNumber,
                AvatarRules.UrlFor(u.AvatarFileName),
                u.CreatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ProfileDto> UpdateProfileAsync(
        Guid userId,
        string name,
        string? bio,
        string? phoneNumber,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(name);

        var user = await FindUserAsync(userId);
        user.Name = name;
        user.Bio = bio;
        if (user.PhoneNumber != phoneNumber)
        {
            // Set directly rather than with SetPhoneNumberAsync, which would also end every session.
            user.PhoneNumber = phoneNumber;
            user.PhoneNumberConfirmed = false;
        }

        EnsureSucceeded(await _userManager.UpdateAsync(user), "Updating the profile");

        return (await GetProfileAsync(userId, cancellationToken))!;
    }

    public async Task<string?> SetAvatarAsync(Guid userId, string? fileName, CancellationToken cancellationToken)
    {
        var user = await FindUserAsync(userId);
        var previous = user.AvatarFileName;
        user.AvatarFileName = fileName;

        EnsureSucceeded(await _userManager.UpdateAsync(user), "Updating the profile picture");

        return previous;
    }

    public async Task<AuthenticatedUser> ChangePasswordAsync(
        Guid userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(currentPassword);
        ArgumentNullException.ThrowIfNull(newPassword);

        var user = await FindUserAsync(userId);

        // Identity renews the security stamp, which ends every session issued before.
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code == PasswordMismatchCode))
            {
                throw new ValidationException(
                    [new ValidationFailure("CurrentPassword", ErrorMessages.IncorrectPassword)]);
            }

            ThrowForFailedPassword(result, "NewPassword");
        }

        return await AuthenticateAsync(user, cancellationToken);
    }

    public async Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(password);

        var user = await _userManager.FindByIdAsync(userId.ToString());
        return user is not null && await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task<AccountToken?> CreatePasswordResetTokenAsync(string email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var user = await _userManager.FindByEmailAsync(email);
        if (user?.Email is null)
        {
            return null;
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        return new AccountToken(user.Id, user.Name, user.Email, token);
    }

    public async Task<bool> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(newPassword);

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        // Identity checks the token's purpose, expiry and the security stamp it was issued with. The reset
        // renews the stamp, so the same link cannot be used twice and every session ends.
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);
        if (result.Succeeded)
        {
            return true;
        }

        if (result.Errors.Any(e => e.Code == InvalidTokenCode))
        {
            return false;
        }

        ThrowForFailedPassword(result, "NewPassword");
        return false;
    }

    public async Task<AccountToken> CreateEmailChangeTokenAsync(
        Guid userId,
        string newEmail,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(newEmail);

        var user = await FindUserAsync(userId);
        var token = await _userManager.GenerateChangeEmailTokenAsync(user, newEmail);

        // Addressed to the new email: opening the link proves the user controls it.
        return new AccountToken(user.Id, user.Name, newEmail, token);
    }

    public async Task<bool> ConfirmEmailChangeAsync(
        Guid userId,
        string newEmail,
        string token,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(newEmail);
        ArgumentNullException.ThrowIfNull(token);

        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return false;
        }

        // The email doubles as the user name, so both change together or not at all.
        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

        IdentityResult result;
        try
        {
            // Checks the token (which is bound to this new email), then renews the security stamp.
            result = await _userManager.ChangeEmailAsync(user, newEmail, token);
            if (result.Succeeded)
            {
                result = await _userManager.SetUserNameAsync(user, newEmail);
            }
        }
        catch (DbUpdateException ex) when (DbExceptionClassifier.IsUniqueConstraintViolation(ex))
        {
            throw new ConflictException(ErrorMessages.DuplicateEmail);
        }

        if (!result.Succeeded)
        {
            var codes = result.Errors.Select(e => e.Code).ToList();
            if (codes.Contains(InvalidTokenCode))
            {
                return false;
            }

            if (codes.Exists(code => DuplicateErrorCodes.Contains(code)))
            {
                throw new ConflictException(ErrorMessages.DuplicateEmail);
            }

            throw new InvalidOperationException($"Changing the email failed: {string.Join(", ", codes)}.");
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<ApplicationUser> FindUserAsync(Guid userId) =>
        await _userManager.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException(ErrorMessages.UserNotFound);

    private async Task<AuthenticatedUser> AuthenticateAsync(ApplicationUser user, CancellationToken cancellationToken)
    {
        var dto = await GetUserByIdAsync(user.Id, cancellationToken)
            ?? throw new NotFoundException(ErrorMessages.UserNotFound);

        return new AuthenticatedUser(dto, SessionStamps.FromSecurityStamp(user.SecurityStamp));
    }

    private static UserSummaryDto ToSummary(ApplicationUser user, string role) =>
        new(user.Id, user.Name, user.Email ?? string.Empty, role, AvatarRules.UrlFor(user.AvatarFileName));

    private static void EnsureRoleStepSucceeded(IdentityResult result, string operation) =>
        EnsureSucceeded(result, operation, ErrorMessages.ConcurrentRoleChange);

    // A concurrency failure means someone else changed the same record at the same moment.
    private static void EnsureSucceeded(
        IdentityResult result,
        string operation,
        string conflictMessage = ErrorMessages.ConcurrentAccountChange)
    {
        if (result.Succeeded)
        {
            return;
        }

        var codes = result.Errors.Select(e => e.Code).ToList();
        if (codes.Contains(ConcurrencyFailureCode))
        {
            throw new ConflictException(conflictMessage);
        }

        throw new InvalidOperationException($"{operation} failed: {string.Join(", ", codes)}.");
    }

    private void ThrowForFailedCreate(IdentityResult result)
    {
        var codes = result.Errors.Select(e => e.Code).ToList();

        if (codes.Exists(code => DuplicateErrorCodes.Contains(code)))
        {
            throw new ConflictException(ErrorMessages.DuplicateEmail);
        }

        _logger.LogWarning("User creation rejected by Identity: {ErrorCodes}", codes);

        var failures = result.Errors.Select(e => new ValidationFailure(
            e.Code.StartsWith(PasswordErrorCodePrefix, StringComparison.Ordinal) ? "Password" : string.Empty,
            e.Description));

        throw new ValidationException(failures);
    }

    // Reports the password policy's errors under the request's password field.
    private void ThrowForFailedPassword(IdentityResult result, string passwordField)
    {
        var codes = result.Errors.Select(e => e.Code).ToList();
        if (codes.Contains(ConcurrencyFailureCode))
        {
            throw new ConflictException(ErrorMessages.ConcurrentAccountChange);
        }

        _logger.LogWarning("Password rejected by Identity: {ErrorCodes}", codes);

        throw new ValidationException(result.Errors.Select(e => new ValidationFailure(
            e.Code.StartsWith(PasswordErrorCodePrefix, StringComparison.Ordinal) ? passwordField : string.Empty,
            e.Description)));
    }
}
