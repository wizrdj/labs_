using SaFit.Application.DTOs;

namespace SaFit.Application.Interfaces;

public interface IAuthService
{
    Task<UserResponseDto> RegisterAsync(RegisterDto dto);
    Task<LoginResponseDto> LoginAsync(LoginDto dto);
    Task<LoginResponseDto> RefreshAsync(RefreshTokenDto dto);
    Task LogoutAsync(Guid userId);
    Task RevokeAsync(Guid userId, string refreshToken);

    Task ForgotPasswordAsync(ForgotPasswordDto dto);
    Task ResetPasswordAsync(ResetPasswordDto dto);
    Task ChangePasswordAsync(Guid userId, ChangePasswordDto dto);
    Task<bool> ConfirmEmailAsync(Guid userId, string token);

    Task<UserResponseDto?> GetProfileAsync(Guid userId);
}
