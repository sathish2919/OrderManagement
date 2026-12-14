using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.SqlClient;

namespace OrderManagement.Infrastructure.Persistence;

public static class DatabaseInitialization
{
    public static async Task InitializeOnceAsync(
        string connectionString,
        string stateDirectory,
        Func<CancellationToken, Task> initialize,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateDirectory);
        ArgumentNullException.ThrowIfNull(initialize);

        var connection = new SqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrWhiteSpace(connection.DataSource) || string.IsNullOrWhiteSpace(connection.InitialCatalog))
            throw new InvalidOperationException("The connection string must specify a SQL Server and database for initialization.");

        var identity = $"{connection.DataSource.Trim().ToUpperInvariant()}\n{connection.InitialCatalog.Trim().ToUpperInvariant()}";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        Directory.CreateDirectory(stateDirectory);
        var markerPath = Path.Combine(stateDirectory, $"{hash}.state");

        await using var marker = new FileStream(markerPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        if (marker.Length == 1 && marker.ReadByte() == 1)
            return;
        if (marker.Length != 0)
            throw new InvalidOperationException($"Database initialization state is invalid: {markerPath}");

        await initialize(cancellationToken);
        await marker.WriteAsync(new byte[] { 1 }, cancellationToken);
        marker.Flush(flushToDisk: true);
    }
}
