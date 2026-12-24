using TaskManagement.Application.DTOs.Auth;

namespace TaskManagement.Application.Interfaces;

public interface ITokenService
{
    LoginResponse CreateAccessToken(AuthenticatedUser user);
}
