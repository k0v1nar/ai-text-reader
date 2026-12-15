using AIBookReader.Application.Catalog.Commands.DeleteBook;
using AIBookReader.Application.Catalog.Commands.ImportBook;
using AIBookReader.Application.Catalog.Commands.UpdateBook;
using AIBookReader.Application.Catalog.Queries.GetBookById;
using AIBookReader.Application.Catalog.Queries.GetBooks;
using AIBookReader.Application.Translation.Commands.StartTranslation;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Translations;
using AIBookReader.Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AIBookReader.Api.Controllers;

/// <summary>
/// CRUD книг и запуск перевода.
/// </summary>
[ApiController]
[Route("api/books")]
[Authorize]
public sealed class BooksController : ControllerBase
{
    private readonly IMediator _mediator;

    public BooksController(IMediator mediator) => _mediator = mediator;

    /// <summary>
    /// Возвращает постраничный список книг с фильтрами и сортировкой.
    /// </summary>
    /// <param name="search">Поиск по названию/автору.</param>
    /// <param name="status">Фильтр по статусу (<see cref="BookStatus"/>).</param>
    /// <param name="sortBy">Поле сортировки: <c>createdAt</c>, <c>title</c>, <c>author</c>.</param>
    /// <param name="sortDesc">Сортировка по убыванию.</param>
    /// <param name="page">Номер страницы (с 1).</param>
    /// <param name="pageSize">Размер страницы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Страница книг.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BookListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookListItemDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] bool sortDesc = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await _mediator.Send(new GetBooksQuery(search, status, sortBy, sortDesc, page, pageSize), ct));

    /// <summary>
    /// Возвращает книгу с метаданными и списком глав (для быстрого перехода).
    /// </summary>
    /// <param name="id">Идентификатор книги.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Детали книги или 404.</returns>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(BookDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetailsDto>> GetById(Guid id, CancellationToken ct)
    {
        var dto = await _mediator.Send(new GetBookByIdQuery(id), ct);
        return dto is null ? NotFound() : Ok(dto);
    }

    /// <summary>
    /// Импортирует книгу из FB2/TXT-файла: парсит главы, сохраняет в БД.
    /// </summary>
    /// <param name="file">Загружаемый файл.</param>
    /// <param name="request">Метаданные и правило разбиения.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Идентификатор созданной книги.</returns>
    /// <response code="201">Книга импортирована.</response>
    /// <response code="400">Файл отсутствует или неверный формат.</response>
    [HttpPost("import")]
    [Authorize(Policy = "Admin")]
    [IgnoreAntiforgeryToken]
    [RequestSizeLimit(100 * 1024 * 1024)]
    [ProducesResponseType(typeof(ImportBookResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ImportBookResponse>> Import(
        IFormFile file, [FromForm] CreateBookRequest request, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return BadRequest(new ProblemDetails { Title = "File is required." });

        if (!Enum.TryParse<SourceFormat>(request.SourceFormat, ignoreCase: true, out var format))
            return BadRequest(new ProblemDetails { Title = $"Invalid sourceFormat: {request.SourceFormat}" });

        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(claim, out var userId)) return Unauthorized();

        await using var stream = file.OpenReadStream();
        var cmd = new ImportBookCommand(
            request.Title, request.Author, request.OriginalLanguage, request.TargetLanguage,
            format, request.SplitRule, stream, userId);

        var bookId = await _mediator.Send(cmd, ct);
        return CreatedAtAction(nameof(GetById), new { id = bookId }, new ImportBookResponse(bookId));
    }

    /// <summary>
    /// Обновляет метаданные книги (название, автор, языки).
    /// </summary>
    /// <param name="id">Идентификатор книги.</param>
    /// <param name="request">Новые метаданные.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateBookRequest request, CancellationToken ct)
    {
        await _mediator.Send(new UpdateBookCommand(
            id, request.Title, request.Author, request.OriginalLanguage, request.TargetLanguage), ct);
        return NoContent();
    }

    /// <summary>
    /// Удаляет книгу и каскадно все её главы/переводы/задачи.
    /// </summary>
    /// <param name="id">Идентификатор книги.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>204 при успехе.</returns>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteBookCommand(id), ct);
        return NoContent();
    }

    /// <summary>
    /// Ставит в очередь перевод всех непереведённых глав книги.
    /// </summary>
    /// <param name="id">Идентификатор книги.</param>
    /// <param name="force">Перевести заново даже уже переведённые главы.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Количество поставленных в очередь глав.</returns>
    /// <response code="202">Задачи поставлены в очередь.</response>
    [HttpPost("{id:guid}/translate")]
    [Authorize(Policy = "Admin")]
    [ProducesResponseType(typeof(StartTranslationResponse), StatusCodes.Status202Accepted)]
    public async Task<ActionResult<StartTranslationResponse>> StartTranslation(
        Guid id, [FromQuery] bool force = false, CancellationToken ct = default)
    {
        var enqueued = await _mediator.Send(new StartTranslationCommand(id, force), ct);
        return Accepted(new StartTranslationResponse(enqueued));
    }
}