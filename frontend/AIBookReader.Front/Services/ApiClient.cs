using AIBookReader.Contracts.Http.Audit;
using AIBookReader.Contracts.Http.Auth;
using AIBookReader.Contracts.Http.Books;
using AIBookReader.Contracts.Http.Chapters;
using AIBookReader.Contracts.Http.Common;
using AIBookReader.Contracts.Http.Queue;
using AIBookReader.Contracts.Http.Translations;
using AIBookReader.Contracts.Http.Users;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace AIBookReader.Front.Services;

public sealed class ApiClient
{
    private readonly HttpClient _http;
    private readonly AuthState _auth;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    public ApiClient(HttpClient http, AuthState auth)
    {
        _http = http;
        _auth = auth;
    }

    private HttpRequestMessage Req(HttpMethod method, string url)
    {
        var req = new HttpRequestMessage(method, url);
        if (_auth.AccessToken is not null)
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _auth.AccessToken);
        return req;
    }

    private async Task<HttpResponseMessage> SendWithRefreshAsync(
        Func<HttpRequestMessage> factory,
        CancellationToken ct)
    {
        var req = factory();
        var resp = await _http.SendAsync(req, ct);
        req.Dispose();

        if (resp.StatusCode == HttpStatusCode.Unauthorized && await TryRefreshAsync(ct))
        {
            resp.Dispose();
            req = factory();
            resp = await _http.SendAsync(req, ct);
            req.Dispose();
        }

        return resp;
    }

    private async Task<T?> Send<T>(Func<HttpRequestMessage> factory, CancellationToken ct = default)
    {
        using var resp = await SendWithRefreshAsync(factory, ct);
        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));
        return await resp.Content.ReadFromJsonAsync<T>(cancellationToken: ct);
    }

    private async Task SendVoid(Func<HttpRequestMessage> factory, CancellationToken ct = default)
    {
        using var resp = await SendWithRefreshAsync(factory, ct);
        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));
    }

    private async Task<bool> TryRefreshAsync(CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_auth.RefreshToken)) return false;

        await _refreshLock.WaitAsync(ct);
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/refresh")
            {
                Content = JsonContent.Create(new RefreshRequest { RefreshToken = _auth.RefreshToken })
            };

            using var resp = await _http.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode) return false;

            var data = await resp.Content.ReadFromJsonAsync<RefreshResponse>(cancellationToken: ct);
            if (data is null || string.IsNullOrEmpty(data.AccessToken)) return false;

            await _auth.UpdateTokensAsync(data.AccessToken, data.RefreshToken);
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // --- Auth ---
    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        using var resp = await _http.PostAsJsonAsync("/api/auth/login", request, ct);
        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, "Неверный логин или пароль");

        return (await resp.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken: ct))!;
    }

    // --- Books (paged) ---
    public Task<PagedResult<BookListItemDto>?> GetBooksAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        string? status = null,
        string sortBy = "createdAt",
        bool sortDesc = true,
        CancellationToken ct = default)
    {
        var url = $"/api/books?page={page}&pageSize={pageSize}" +
                  $"&sortBy={Uri.EscapeDataString(sortBy)}&sortDesc={sortDesc}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(status)) url += $"&status={Uri.EscapeDataString(status)}";
        return Send<PagedResult<BookListItemDto>>(() => Req(HttpMethod.Get, url), ct);
    }

    public Task<BookDetailsDto?> GetBookAsync(Guid id, CancellationToken ct = default) =>
        Send<BookDetailsDto>(() => Req(HttpMethod.Get, $"/api/books/{id}"), ct);

    // --- Chapters (paged) ---
    public Task<PagedResult<ChapterSummaryDto>?> GetChaptersAsync(
        Guid bookId,
        int page = 1,
        int pageSize = 50,
        string? search = null,
        string? status = null,
        CancellationToken ct = default)
    {
        var url = $"/api/books/{bookId}/chapters?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(status)) url += $"&status={Uri.EscapeDataString(status)}";
        return Send<PagedResult<ChapterSummaryDto>>(() => Req(HttpMethod.Get, url), ct);
    }

    public Task<ChapterDetailsDto?> GetChapterAsync(Guid bookId, Guid chapterId, CancellationToken ct = default) =>
        Send<ChapterDetailsDto>(() => Req(HttpMethod.Get, $"/api/books/{bookId}/chapters/{chapterId}"), ct);

    public Task<TranslationDto?> GetTranslationAsync(Guid chapterId, CancellationToken ct = default) =>
        Send<TranslationDto>(() => Req(HttpMethod.Get, $"/api/books/chapters/{chapterId}/translation"), ct);

    // --- Import ---
    public async Task<Guid> ImportBookAsync(
        CreateBookRequest model,
        Func<Stream> openStream,
        string fileName,
        CancellationToken ct = default)
    {
        HttpRequestMessage Factory()
        {
            var stream = openStream();
            var content = new MultipartFormDataContent();
            content.Add(new StreamContent(stream), "file", fileName);
            content.Add(new StringContent(model.Title), "title");
            if (!string.IsNullOrWhiteSpace(model.Author))
                content.Add(new StringContent(model.Author), "author");
            content.Add(new StringContent(model.OriginalLanguage), "originalLanguage");
            content.Add(new StringContent(model.TargetLanguage), "targetLanguage");
            content.Add(new StringContent(model.SourceFormat), "sourceFormat");
            if (!string.IsNullOrWhiteSpace(model.SplitRule))
                content.Add(new StringContent(model.SplitRule), "splitRule");

            var req = new HttpRequestMessage(HttpMethod.Post, "/api/books/import")
            {
                Content = content
            };
            if (_auth.AccessToken is not null)
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _auth.AccessToken);
            return req;
        }

        using var resp = await SendWithRefreshAsync(Factory, ct);
        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));

        var result = await resp.Content.ReadFromJsonAsync<ImportBookResponse>(cancellationToken: ct);
        return result!.BookId;
    }

    // --- Translate ---
    public async Task<int> StartTranslationAsync(Guid bookId, bool force = false, CancellationToken ct = default)
    {
        var url = force
            ? $"/api/books/{bookId}/translate?force=true"
            : $"/api/books/{bookId}/translate";
        var r = await Send<StartTranslationResponse>(() => Req(HttpMethod.Post, url), ct);
        return r?.Enqueued ?? 0;
    }

    // --- Queue (paged) ---
    public Task<PagedResult<QueueMonitorItemDto>?> GetQueueMonitorAsync(
        int page = 1,
        int pageSize = 50,
        string? status = null,
        Guid? bookId = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var url = $"/api/queue/monitor?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(status)) url += $"&status={Uri.EscapeDataString(status)}";
        if (bookId.HasValue) url += $"&bookId={bookId.Value}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
        return Send<PagedResult<QueueMonitorItemDto>>(() => Req(HttpMethod.Get, url), ct);
    }

    public Task<QueueBookDto?> GetBookQueueAsync(Guid bookId, CancellationToken ct = default) =>
        Send<QueueBookDto>(() => Req(HttpMethod.Get, $"/api/queue/books/{bookId}"), ct);

    public Task RetryChapterAsync(Guid chapterId, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Post, $"/api/queue/chapters/{chapterId}/retry"), ct);

    public Task CancelChapterAsync(Guid chapterId, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Post, $"/api/queue/chapters/{chapterId}/cancel"), ct);

    // --- Books CRUD ---
    public Task UpdateBookAsync(Guid id, UpdateBookRequest request, CancellationToken ct = default) =>
        SendVoid(() =>
        {
            var req = Req(HttpMethod.Put, $"/api/books/{id}");
            req.Content = JsonContent.Create(request);
            return req;
        }, ct);

    public Task DeleteBookAsync(Guid id, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Delete, $"/api/books/{id}"), ct);

    // --- Chapters CRUD ---
    public Task UpdateChapterAsync(Guid bookId, Guid chapterId, UpdateChapterRequest request, CancellationToken ct = default) =>
        SendVoid(() =>
        {
            var req = Req(HttpMethod.Put, $"/api/books/{bookId}/chapters/{chapterId}");
            req.Content = JsonContent.Create(request);
            return req;
        }, ct);

    public Task DeleteChapterAsync(Guid bookId, Guid chapterId, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Delete, $"/api/books/{bookId}/chapters/{chapterId}"), ct);

    // --- Translations CRUD ---
    public Task UpdateTranslationAsync(Guid id, UpdateTranslationRequest request, CancellationToken ct = default) =>
        SendVoid(() =>
        {
            var req = Req(HttpMethod.Put, $"/api/translations/{id}");
            req.Content = JsonContent.Create(request);
            return req;
        }, ct);

    public Task DeleteTranslationAsync(Guid id, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Delete, $"/api/translations/{id}"), ct);

    // --- Users (paged) ---
    public Task<PagedResult<UserDto>?> GetUsersAsync(
        int page = 1,
        int pageSize = 20,
        string? search = null,
        string? role = null,
        CancellationToken ct = default)
    {
        var url = $"/api/users?page={page}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(search)) url += $"&search={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(role)) url += $"&role={Uri.EscapeDataString(role)}";
        return Send<PagedResult<UserDto>>(() => Req(HttpMethod.Get, url), ct);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        using var resp = await SendWithRefreshAsync(() =>
        {
            var req = Req(HttpMethod.Post, "/api/users");
            req.Content = JsonContent.Create(request);
            return req;
        }, ct);

        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));

        return (await resp.Content.ReadFromJsonAsync<UserDto>(cancellationToken: ct))!;
    }

    public async Task<UserDto> UpdateUserAsync(Guid id, UpdateUserRequest request, CancellationToken ct = default)
    {
        using var resp = await SendWithRefreshAsync(() =>
        {
            var req = Req(HttpMethod.Put, $"/api/users/{id}");
            req.Content = JsonContent.Create(request);
            return req;
        }, ct);

        if (!resp.IsSuccessStatusCode)
            throw new ApiException((int)resp.StatusCode, await resp.Content.ReadAsStringAsync(ct));

        return (await resp.Content.ReadFromJsonAsync<UserDto>(cancellationToken: ct))!;
    }

    public Task DeleteUserAsync(Guid id, CancellationToken ct = default) =>
        SendVoid(() => Req(HttpMethod.Delete, $"/api/users/{id}"), ct);

    // --- Audit (paged) ---
    public Task<PagedResult<AuditEventDto>?> GetAuditAsync(
        int page = 1,
        int pageSize = 50,
        Guid? userId = null,
        string? entityType = null,
        Guid? entityId = null,
        string? action = null,
        CancellationToken ct = default)
    {
        var url = $"/api/audit?page={page}&pageSize={pageSize}";
        if (userId.HasValue) url += $"&userId={userId.Value}";
        if (!string.IsNullOrWhiteSpace(entityType)) url += $"&entityType={Uri.EscapeDataString(entityType)}";
        if (entityId.HasValue) url += $"&entityId={entityId.Value}";
        if (!string.IsNullOrWhiteSpace(action)) url += $"&action={Uri.EscapeDataString(action)}";
        return Send<PagedResult<AuditEventDto>>(() => Req(HttpMethod.Get, url), ct);
    }
}