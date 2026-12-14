using OrderManagement.Infrastructure.Persistence;

namespace OrderManagement.Tests.Infrastructure;

public sealed class DatabaseInitializationTests : IDisposable
{
    private readonly string _stateDirectory = Path.Combine(Path.GetTempPath(), "OrderManagementTests", Guid.NewGuid().ToString("N"));
    private const string ConnectionString = "Server=localhost;Database=TestDb;Integrated Security=True";

    [Fact]
    public async Task InitializeOnceAsync_OnlyInitializesOnceForSameDatabase()
    {
        var calls = 0;
        Task Initialize(CancellationToken _) { calls++; return Task.CompletedTask; }

        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync("Server=LOCALHOST;Database=testdb;User Id=user;Password=secret", _stateDirectory, Initialize);

        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_RetriesAfterFailure()
    {
        var calls = 0;
        Task Initialize(CancellationToken _)
        {
            calls++;
            return calls == 1 ? Task.FromException(new InvalidOperationException("Initialization failed")) : Task.CompletedTask;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize));
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_InitializesEachDatabaseSeparately()
    {
        var calls = 0;
        Task Initialize(CancellationToken _) { calls++; return Task.CompletedTask; }

        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, Initialize);
        await DatabaseInitialization.InitializeOnceAsync("Server=localhost;Database=OtherDb;Integrated Security=True", _stateDirectory, Initialize);

        Assert.Equal(2, calls);
    }

    [Fact]
    public async Task InitializeOnceAsync_RequiresServerAndDatabase()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(
            "Server=localhost;Integrated Security=True", _stateDirectory, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InitializeOnceAsync_RejectsInvalidState()
    {
        await DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, _ => Task.CompletedTask);
        var marker = Assert.Single(Directory.GetFiles(_stateDirectory));
        await File.WriteAllTextAsync(marker, "invalid");

        await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseInitialization.InitializeOnceAsync(
            ConnectionString, _stateDirectory, _ => Task.CompletedTask));
    }

    [Fact]
    public async Task InitializeOnceAsync_RejectsConcurrentInitialization()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = DatabaseInitialization.InitializeOnceAsync(ConnectionString, _stateDirectory, async _ =>
        {
            entered.SetResult();
            await release.Task;
        });

        await entered.Task;
        try
        {
            await Assert.ThrowsAsync<IOException>(() => DatabaseInitialization.InitializeOnceAsync(
                ConnectionString, _stateDirectory, _ => Task.CompletedTask));
        }
        finally
        {
            release.SetResult();
            await first;
        }
    }

    public void Dispose()
    {
        if (Directory.Exists(_stateDirectory))
            Directory.Delete(_stateDirectory, recursive: true);
    }
}
