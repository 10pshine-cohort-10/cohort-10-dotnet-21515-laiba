using TaskManagement.Application.DTOs.Auth;
using TaskManagement.Application.DTOs.Users;

namespace TaskManagement.Application.Interfaces;

/// <summary>
/// Issues signed access tokens for authenticated users.
/// </summary>
public interface ITokenService
{
    LoginResponse CreateAccessToken(UserDto user);
}
