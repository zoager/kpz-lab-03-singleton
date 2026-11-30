using System.Runtime.InteropServices;
using System.Text;

namespace KpzDemo;

public sealed class DocumentSaver
{
    private readonly object gate = new();
    public static DocumentSaver Instance { get; } = new();
    public string Folder { get; } = Path.Combine(
        Environment.GetEnvironmentVariable("KPZ_LAB03_DATA") ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "KpzLabs", "Compatibility");
    private DocumentSaver() { }

    public void Save(string file, string text, bool append = false)
    {
        lock (gate)
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, file);
            if (append) File.AppendAllText(path, text);
            else File.WriteAllText(path, text);
        }
    }
}

public sealed class Logger
{
    private readonly DocumentSaver saver = DocumentSaver.Instance;
    public static Logger Instance { get; } = new();
    private Logger() { }
    public void Write(string action) => saver.Save("actions.log", $"[{DateTimeOffset.Now:O}] {action}{Environment.NewLine}", true);
}

public sealed class DbManager
{
    private readonly Logger logger = Logger.Instance;
    public static DbManager Instance { get; } = new();
    private DbManager() { }

    public string Describe(string donor, string recipient)
    {
        logger.Write($"Перегляд таблиці — {donor} → {recipient}");
        var rows = Sqlite.Read(Path.Combine(DocumentSaver.Instance.Folder, "compatibility.sqlite"), donor, recipient);
        return $"{donor} → {recipient}: {(rows ? "сумісні" : "несумісні")} за демонстраційною матрицею.";
    }
}

internal static partial class Sqlite
{
    private const int Row = 100;
    private const int Done = 101;
    private const string Schema = """
        CREATE TABLE IF NOT EXISTS compatibility(donor TEXT, recipient TEXT, PRIMARY KEY(donor, recipient));
        INSERT OR IGNORE INTO compatibility VALUES ('A','A'),('A','AB'),('B','B'),('B','AB'),
          ('AB','AB'),('O','O'),('O','A'),('O','B'),('O','AB');
        """;

    public static bool Read(string file, string donor, string recipient)
    {
        if (Open(file, out var database) != 0)
        {
            if (database != 0) Close(database);
            throw new InvalidOperationException("Не вдалося відкрити SQLite.");
        }
        try
        {
            Check(Exec(database, Schema, 0, 0, 0), database);
            Check(Prepare(database, "SELECT 1 FROM compatibility WHERE donor = ?1 AND recipient = ?2", -1, out var query, 0), database);
            try
            {
                Check(Bind(query, 1, Encoding.UTF8.GetBytes(donor), Encoding.UTF8.GetByteCount(donor), -1), database);
                Check(Bind(query, 2, Encoding.UTF8.GetBytes(recipient), Encoding.UTF8.GetByteCount(recipient), -1), database);
                var result = Step(query);
                if (result == Row) return true;
                if (result == Done) return false;
                Check(result, database);
                return false;
            }
            finally { FinalizeStatement(query); }
        }
        finally { Close(database); }
    }

    private static void Check(int status, nint database)
    {
        if (status != 0)
            throw new InvalidOperationException(Marshal.PtrToStringUTF8(ErrorMessage(database)) ?? "Помилка SQLite.");
    }

    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_open", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Open(string path, out nint database);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_exec", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Exec(nint database, string sql, nint callback, nint data, nint error);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_prepare_v2", StringMarshalling = StringMarshalling.Utf8)]
    private static partial int Prepare(nint database, string sql, int length, out nint query, nint tail);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_bind_text")]
    private static partial int Bind(nint query, int index, byte[] value, int length, nint destructor);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_step")]
    private static partial int Step(nint query);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_finalize")]
    private static partial int FinalizeStatement(nint query);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_close")]
    private static partial int Close(nint database);
    [LibraryImport("winsqlite3.dll", EntryPoint = "sqlite3_errmsg")]
    private static partial nint ErrorMessage(nint database);
}
