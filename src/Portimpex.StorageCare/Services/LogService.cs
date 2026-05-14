using System.Text;

namespace Portimpex.StorageCare.Services;

public sealed class LogService
{
    private readonly object _sync = new();
    private readonly StringBuilder _buffer = new();
    public string LogDirectory { get; }
    public string CurrentLogPath { get; }
    public event Action<string>? MessageLogged;

    public LogService(string? baseDirectory = null)
    {
        var root = baseDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PortimpexStorageCare", "Logs");
        Directory.CreateDirectory(root);
        LogDirectory = root;
        CurrentLogPath = Path.Combine(root, $"storage-care-{DateTimeOffset.Now:yyyyMMdd-HHmmss}.log");
    }

    public void Info(string message) => Write("INFO", message);
    public void Warning(string message) => Write("AVISO", message);
    public void Error(string message) => Write("ERRO", message);

    public string Snapshot()
    {
        lock (_sync) return _buffer.ToString();
    }

    public string Export(string destinationDirectory)
    {
        Directory.CreateDirectory(destinationDirectory);
        var destination = Path.Combine(destinationDirectory, Path.GetFileName(CurrentLogPath));
        File.Copy(CurrentLogPath, destination, true);
        return destination;
    }

    private void Write(string level, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz} [{level}] {message}";
        lock (_sync)
        {
            _buffer.AppendLine(line);
            File.AppendAllText(CurrentLogPath, line + Environment.NewLine, Encoding.UTF8);
        }
        MessageLogged?.Invoke(line);
    }
}
