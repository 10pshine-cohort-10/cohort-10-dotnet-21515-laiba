using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Common;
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

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AppDbContext _context;
    private readonly ILogger<IdentityService> _logger;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        AppDbContext context,
        ILogger<IdentityService> logger)
    {
        ArgumentNullException.ThrowIfNull(userManager);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(logger);

        _userManager = userManager;
        _context = context;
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

    public async Task<UserDto?> ValidateCredentialsAsync(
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

        return await GetUserByIdAsync(user.Id, cancellationToken);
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
                        : Roles.User))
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
                u.IsAdmin ? Roles.Admin : Roles.User))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserSummaryDto>(items, page, pageSize, totalCount);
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
}
