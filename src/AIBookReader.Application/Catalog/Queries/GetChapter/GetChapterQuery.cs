using AIBookReader.Contracts.Http.Chapters;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace AIBookReader.Application.Catalog.Queries.GetChapter;

public sealed record GetChapterQuery(Guid BookId, Guid ChapterId) : IRequest<ChapterDetailsDto?>;