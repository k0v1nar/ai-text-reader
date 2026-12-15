using AIBookReader.Contracts.Http.Queue;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Queue.Queries.GetBookQueue;

public sealed record GetBookQueueQuery(Guid BookId) : IRequest<QueueBookDto?>;