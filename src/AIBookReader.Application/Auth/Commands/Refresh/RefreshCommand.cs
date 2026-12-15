using AIBookReader.Contracts.Http.Auth;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Auth.Commands.Refresh;

public sealed record RefreshCommand(string RefreshToken) : IRequest<RefreshResponse>;