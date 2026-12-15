namespace AIBookReader.Application.Abstractions;

public interface IJwtTokenService
{
    string CreateAccessToken(Guid userId, string username, string role);
    string CreateRefreshToken();
}