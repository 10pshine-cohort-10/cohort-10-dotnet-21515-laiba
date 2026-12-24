using FluentValidation;
using Microsoft.Extensions.Logging;
using TaskManagement.Application.Constants;
using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Interfaces;
using TaskManagement.Domain.Constants;

namespace TaskManagement.Application.Services;

public sealed class AuthService : IAuthService
{
    private readonly IIdentityService _identityService;
    private readonly ITokenService _tokenService;
    private readonly IValidator<RegisterRequest> _registerValidator;
    private readonly IValidator<LoginRequest> _loginValidator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IIdentityService identityService,
        ITokenService tokenService,
        IValidator<RegisterRequest> registerValidator,
        IValidator<LoginRequest> loginValidator,
        ILogger<AuthService> logger)
    {
        ArgumentNullException.ThrowIfNull(identityService);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(registerValidator);
        ArgumentNullException.ThrowIfNull(loginValidator);
        ArgumentNullException.ThrowIfNull(logger);

        _identityService = identityService;
        _tokenService = tokenService;
        _registerValidator = registerValidator;
        _loginValidator = loginValidator;
        _logger = logger;
    }

    public async Task<UserDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var validation = await _registerValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            _logger.LogWarning("Registration failed: request validation failed");
            throw new ValidationException(validation.Errors);
        }

        var email = request.Email.Trim();
        if (await _identityService.EmailExistsAsync(email, cancellationToken))
        {
            _logger.LogWarning("Registration failed: email is already registered");
            throw new ConflictException(ErrorMessages.DuplicateEmail);
        }

        // Public registration always creates a normal user; the role is never taken from the request.
        var user = await _identityService.CreateUserAsync(
            request.Name.Trim(),
            email,
            request.Password,
            Roles.User,
            cancellationToken);

        _logger.LogInformation("User {UserId} registered with role {Role}", user.Id, user.Role);
        return user;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        await _loginValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await _identityService.ValidateCredentialsAsync(
            request.Email.Trim(),
            request.Password,
            cancellationToken);

        if (user is null)
        {
            _logger.LogWarning("Login failed: invalid credentials");
            throw new InvalidCredentialsException();
        }

        _logger.LogInformation("User {UserId} logged in", user.User.Id);
        return _tokenService.CreateAccessToken(user);
    }
}
