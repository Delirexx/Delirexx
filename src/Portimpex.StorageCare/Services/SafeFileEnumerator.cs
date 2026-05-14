namespace Portimpex.StorageCare.Services;

public sealed class SafeFileEnumerator
{
    private readonly PathSafetyService _pathSafety;
    private readonly LogService _log;
    public SafeFileEnumerator(PathSafetyService pathSafety, LogService log) { _pathSafety = pathSafety; _log = log; }

    public IEnumerable<FileInfo> EnumerateFiles(string directory, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory)) yield break;
        var stack = new Stack<string>();
        stack.Push(directory);
        while (stack.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = stack.Pop();
            if (_pathSafety.IsOneDrivePath(current)) { _log.Warning("Ignorado por segurança: caminho protegido pelo OneDrive ou por política corporativa."); continue; }
            DirectoryInfo info;
            try { info = new DirectoryInfo(current); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { _log.Warning($"Não foi possível acessar diretório: {ex.Message}"); continue; }
            if (info.Attributes.HasFlag(FileAttributes.ReparsePoint)) { _log.Warning($"Junction/symlink ignorado: {current}"); continue; }
            FileInfo[] files;
            try { files = info.GetFiles(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log.Warning($"Acesso negado ou arquivo em uso em {current}: {ex.Message}"); continue; }
            foreach (var file in files) yield return file;
            DirectoryInfo[] dirs;
            try { dirs = info.GetDirectories(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _log.Warning($"Não foi possível listar subdiretórios em {current}: {ex.Message}"); continue; }
            foreach (var dir in dirs) stack.Push(dir.FullName);
        }
    }
}
