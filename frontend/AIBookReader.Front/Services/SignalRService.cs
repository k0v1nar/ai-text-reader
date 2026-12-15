using Microsoft.AspNetCore.SignalR.Client;

namespace AIBookReader.Front.Services;

public sealed class SignalRService : IAsyncDisposable
{
    private readonly AuthState _auth;
    private readonly IConfiguration _cfg;
    private readonly ILogger<SignalRService> _log;
    private readonly HashSet<Guid> _bookGroups = new();
    private readonly HashSet<Guid> _chapterGroups = new();
    private bool _wantAdminQueue;
    private HubConnection? _connection;
    private Task? _connectingTask;

    public event Action<Guid, Guid>? TranslationCompleted;
    public event Action<Guid, string, int>? TranslationFailed;
    public event Action<Guid>? BookStatusChanged;
    public event Action? QueueChanged;

    public SignalRService(AuthState auth, IConfiguration cfg, ILogger<SignalRService> log)
    {
        _auth = auth;
        _cfg = cfg;
        _log = log;
    }

    public bool IsConnected => _connection?.State == HubConnectionState.Connected;

    public async Task ConnectAsync(CancellationToken ct = default)
    {
        if (_connection?.State == HubConnectionState.Connected) return;

        if (_connectingTask is not null)
        {
            try { await _connectingTask; } catch { }
            return;
        }

        _connectingTask = ConnectCoreAsync(ct);
        try { await _connectingTask; }
        finally { _connectingTask = null; }
    }

    private async Task ConnectCoreAsync(CancellationToken ct)
    {
        if (_connection is not null)
        {
            try { await _connection.DisposeAsync(); } catch { }
            _connection = null;
        }

        var baseUrl = _cfg["ApiBaseUrl"] ?? "http://localhost:9910";

        _connection = new HubConnectionBuilder()
            .WithUrl($"{baseUrl}/hubs/notifications", o =>
            {
                o.AccessTokenProvider = () => Task.FromResult(_auth.AccessToken);
            })
            .WithAutomaticReconnect()
            .Build();

        _connection.On<Guid, Guid>("TranslationCompleted",
            (chapterId, translationId) => TranslationCompleted?.Invoke(chapterId, translationId));
        _connection.On<Guid, string, int>("TranslationFailed",
            (chapterId, error, attempts) => TranslationFailed?.Invoke(chapterId, error, attempts));
        _connection.On<Guid>("BookStatusChanged",
            bookId => BookStatusChanged?.Invoke(bookId));
        _connection.On("QueueChanged",
            () => QueueChanged?.Invoke());

        _connection.Reconnected += async _ =>
        {
            _log.LogInformation("SignalR reconnected, restoring groups...");
            await RestoreGroupsAsync();
        };
        _connection.Closed += ex =>
        {
            if (ex is not null)
                _log.LogWarning(ex, "SignalR connection closed");
            return Task.CompletedTask;
        };

        await _connection.StartAsync(ct);
        _log.LogInformation("SignalR connected to {Url}", baseUrl);

        // ← ключевой фикс: после первичного ConnectAsync тоже восстанавливаем группы,
        //   если клиент успел их «попросить» пока шёл handshake
        await RestoreGroupsAsync();
    }

    private async Task RestoreGroupsAsync()
    {
        if (_connection?.State != HubConnectionState.Connected) return;
        try
        {
            if (_wantAdminQueue)
                await _connection.InvokeAsync("JoinAdminQueue");
            foreach (var id in _bookGroups.ToArray())
                await _connection.InvokeAsync("JoinBook", id);
            foreach (var id in _chapterGroups.ToArray())
                await _connection.InvokeAsync("JoinChapter", id);
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "RestoreGroups failed");
        }
    }

    public async Task DisconnectAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }
        _bookGroups.Clear();
        _chapterGroups.Clear();
        _wantAdminQueue = false;
    }

    public async Task JoinAdminQueueAsync()
    {
        _wantAdminQueue = true;
        if (_connection?.State == HubConnectionState.Connected)
        {
            try { await _connection.InvokeAsync("JoinAdminQueue"); }
            catch (Exception ex) { _log.LogWarning(ex, "JoinAdminQueue failed"); }
        }
    }

    public async Task JoinBookAsync(Guid bookId)
    {
        _bookGroups.Add(bookId);
        if (_connection?.State == HubConnectionState.Connected)
            await _connection.InvokeAsync("JoinBook", bookId);
    }

    public async Task LeaveBookAsync(Guid bookId)
    {
        _bookGroups.Remove(bookId);
        if (_connection?.State == HubConnectionState.Connected)
            await _connection.InvokeAsync("LeaveBook", bookId);
    }

    public async Task JoinChapterAsync(Guid chapterId)
    {
        _chapterGroups.Add(chapterId);
        if (_connection?.State == HubConnectionState.Connected)
            await _connection.InvokeAsync("JoinChapter", chapterId);
    }

    public async Task LeaveChapterAsync(Guid chapterId)
    {
        _chapterGroups.Remove(chapterId);
        if (_connection?.State == HubConnectionState.Connected)
            await _connection.InvokeAsync("LeaveChapter", chapterId);
    }

    public async ValueTask DisposeAsync() => await DisconnectAsync();
}