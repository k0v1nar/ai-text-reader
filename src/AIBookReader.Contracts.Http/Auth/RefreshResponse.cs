namespace AIBookReader.Contracts.Http.Auth;

public sealed record RefreshResponse(string AccessToken, string RefreshToken);