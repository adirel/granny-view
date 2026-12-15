using System.Globalization;
using Microsoft.Data.Sqlite;

namespace GrannyView.Core.History;

/// <summary>
/// Which photos were already copied (design §6.4). Single source of truth for "new":
/// a row is written only after a successful copy.
/// </summary>
public sealed class ImportHistory : IDisposable
{
    private readonly SqliteConnection _db;
    private readonly Lock _gate = new(); // records arrive from copy threads while the UI checks for new photos

    public ImportHistory(string dbPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(dbPath))!);
        _db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString());
        _db.Open();
        Execute("""
            CREATE TABLE IF NOT EXISTS imports(
                key TEXT PRIMARY KEY,
                destination TEXT NOT NULL,
                imported_utc TEXT NOT NULL)
            """);
    }

    public int Count => Convert.ToInt32(Scalar("SELECT COUNT(*) FROM imports"), CultureInfo.InvariantCulture);

    public bool Contains(PhotoKey key) =>
        Scalar("SELECT 1 FROM imports WHERE key = $k", ("$k", key.ToStorageString())) is not null;

    public void Record(PhotoKey key, string destinationPath) =>
        Execute("INSERT OR IGNORE INTO imports(key, destination, imported_utc) VALUES($k, $d, $t)",
            ("$k", key.ToStorageString()),
            ("$d", destinationPath),
            ("$t", DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture)));

    public void Clear() => Execute("DELETE FROM imports");

    public void Dispose()
    {
        lock (_gate) _db.Dispose();
    }

    private void Execute(string sql, params (string Name, object Value)[] args)
    {
        lock (_gate)
        {
            using var cmd = Command(sql, args);
            cmd.ExecuteNonQuery();
        }
    }

    private object? Scalar(string sql, params (string Name, object Value)[] args)
    {
        lock (_gate)
        {
            using var cmd = Command(sql, args);
            return cmd.ExecuteScalar();
        }
    }

    private SqliteCommand Command(string sql, (string Name, object Value)[] args)
    {
        var cmd = _db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value);
        return cmd;
    }
}
