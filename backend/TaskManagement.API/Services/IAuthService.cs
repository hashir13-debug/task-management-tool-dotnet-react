using TaskManagement.API.DTOs;

namespace TaskManagement.API.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto request);
    Task<UserProfileDto> GetProfileAsync(int userId);
    Task<IEnumerable<UserSummaryDto>> GetAllUsersAsync();
}
