using AIBookReader.Contracts.Http.Users;

namespace AIBookReader.Contracts.Http.Auth;

public sealed record LoginResponse(string AccessToken, string RefreshToken, UserDto User);