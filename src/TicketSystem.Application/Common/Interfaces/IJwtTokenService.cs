using TicketSystem.Domain.Entities;

namespace TicketSystem.Application.Common.Interfaces;

public interface IJwtTokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) CreateAccessToken(User user);
    string GenerateRefreshToken();
}
