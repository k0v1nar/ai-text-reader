using AIBookReader.Application.Abstractions.Repositories;
using AIBookReader.Application.Common.Abstractions;
using AIBookReader.Application.Common.Exceptions;
using AIBookReader.Application.Users.Commands.DeleteUser;
using MediatR;

public sealed class DeleteUserCommandHandler : IRequestHandler<DeleteUserCommand, Unit>
{
    private readonly IUserRepository _users;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditLogger _audit;

    public DeleteUserCommandHandler(
        IUserRepository users, ICurrentUser currentUser, IAuditLogger audit)
    {
        _users = users;
        _currentUser = currentUser;
        _audit = audit;
    }

    public async Task<Unit> Handle(DeleteUserCommand request, CancellationToken ct)
    {
        if (_currentUser.UserId == request.Id)
            throw new InvalidOperationException("Cannot delete yourself.");

        var deleted = await _users.DeleteAsync(request.Id, ct);
        if (!deleted) throw new NotFoundException($"User {request.Id} not found.");

        await _audit.LogAsync("User", request.Id.ToString(), "user.deleted", ct: ct);
        return Unit.Value;
    }
}
