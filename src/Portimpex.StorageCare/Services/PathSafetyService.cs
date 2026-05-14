using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class PathSafetyService
{
    private static readonly HashSet<string> NeverDeleteExtensions = new(StringComparer.OrdinalIgnoreCase)
    { ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".pdf", ".xml", ".csv", ".txt", ".msg", ".eml", ".zip", ".rar", ".7z" };
    private readonly WindowsKnownFoldersService _knownFolders;

    public PathSafetyService(WindowsKnownFoldersService? knownFolders = null) => _knownFolders = knownFolders ?? new WindowsKnownFoldersService();

    public bool IsProtectedPath(string path) => IsOneDrivePath(path) || IsKnownUserDataPath(path) || IsCriticalSystemPath(path) || ContainsCorporateWorkFolder(path) || IsRootPath(path) || HasNeverDeleteExtension(path);

    public bool CanDelete(string path, CleanupCategory category)
    {
        if (IsProtectedPath(path)) return false;
        if (category is CleanupCategory.DownloadsRevisar or CleanupCategory.ArquivoGrande or CleanupCategory.OneDriveProtegido or CleanupCategory.SistemaProtegido or CleanupCategory.DellRevisar) return false;
        return true;
    }

    public string GetProtectionReason(string path)
    {
        if (IsOneDrivePath(path)) return "Caminho protegido pelo OneDrive ou por política corporativa.";
        if (IsKnownUserDataPath(path)) return "Pasta de usuário/documentos corporativos protegida.";
        if (IsCriticalSystemPath(path)) return "Área crítica do Windows ou de programas protegida.";
        if (ContainsCorporateWorkFolder(path)) return "Pasta de trabalho, importação, exportação ou comércio exterior protegida.";
        if (IsRootPath(path)) return "Diretório raiz protegido.";
        if (HasNeverDeleteExtension(path)) return "Extensão de documento corporativo protegida contra limpeza automática.";
        return "Sem bloqueio conhecido.";
    }

    public bool IsOneDrivePath(string path)
    {
        var normalized = Normalize(path);
        if (normalized.Contains("onedrive", StringComparison.OrdinalIgnoreCase)) return true;
        var profile = Normalize(_knownFolders.UserProfile);
        return IsUnder(normalized, Path.Combine(profile, "OneDrive")) || normalized.Contains("onedrive -", StringComparison.OrdinalIgnoreCase) || normalized.Contains("onedrive –", StringComparison.OrdinalIgnoreCase);
    }

    public bool IsKnownUserDataPath(string path)
    {
        var normalized = Normalize(path);
        if (IsOneDrivePath(normalized)) return true;
        return _knownFolders.ProtectedUserFolders().Any(folder => IsUnder(normalized, Normalize(folder)));
    }

    public bool IsCriticalSystemPath(string path)
    {
        var normalized = Normalize(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var windows = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
        var programFiles = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles));
        var programFilesX86 = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86));
        var commonData = Normalize(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
        var users = Path.GetPathRoot(_knownFolders.UserProfile) is { } root ? Normalize(Path.Combine(root, "Users")) : "C:\\Users";
        return new[] { windows, programFiles, programFilesX86, users, commonData }
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Any(folder => string.Equals(normalized, folder.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase));
    }

    public bool IsSafeTempPath(string path)
    {
        var normalized = Normalize(path);
        var temp = Normalize(Path.GetTempPath());
        return IsUnder(normalized, temp) && !IsOneDrivePath(normalized);
    }

    private static bool ContainsCorporateWorkFolder(string path) => new[] { "comercio exterior", "comércio exterior", "importacao", "importação", "exportacao", "exportação", "trabalho", "corporativo" }.Any(t => path.Contains(t, StringComparison.OrdinalIgnoreCase));
    private static bool HasNeverDeleteExtension(string path) => NeverDeleteExtensions.Contains(Path.GetExtension(path));
    private static bool IsRootPath(string path) => Path.GetPathRoot(Normalize(path))?.TrimEnd('\\', '/') == Normalize(path).TrimEnd('\\', '/');
    private static bool IsUnder(string path, string root) => !string.IsNullOrWhiteSpace(root) && (string.Equals(path.TrimEnd('\\','/'), root.TrimEnd('\\','/'), StringComparison.OrdinalIgnoreCase) || path.StartsWith(root.TrimEnd('\\','/') + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || path.StartsWith(root.TrimEnd('\\','/') + Path.AltDirectorySeparatorChar, StringComparison.OrdinalIgnoreCase));
    private static string Normalize(string path) => string.IsNullOrWhiteSpace(path) ? string.Empty : Path.GetFullPath(Environment.ExpandEnvironmentVariables(path.Replace('/', Path.DirectorySeparatorChar)));
}
