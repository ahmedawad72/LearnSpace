using LMS.Application.Abstractions;
using LMS.Shared.Contracts;
using MediatR;

namespace LMS.Application.Cqrs;

public sealed record RegisterUserCommand(RegisterRequest Request) : IRequest;

public sealed class RegisterUserCommandHandler(IIdentityService identityService) : IRequestHandler<RegisterUserCommand>
{
    public Task Handle(RegisterUserCommand command, CancellationToken cancellationToken) 
        => identityService.RegisterAsync(command.Request, cancellationToken);
}
