namespace AIBookReader.Contracts.Http.Users;

public sealed record UserDto(Guid Id, string Username, string Role);