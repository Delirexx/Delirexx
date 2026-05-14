using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Services;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class CleanupEngineTests
{
    [Fact]
    public async Task NaoApagaCaminhoProtegidoOneDrive()
    {
        using var temp = new TempFolder();
        var protectedFile = Path.Combine(temp.Path, "OneDrive - PORTIMPEX", "arquivo.tmp");
        Directory.CreateDirectory(Path.GetDirectoryName(protectedFile)!);
        await File.WriteAllTextAsync(protectedFile, "x");
        File.SetLastWriteTime(protectedFile, DateTime.Now.AddDays(-10));
        var log = new LogService(Path.Combine(temp.Path, "logs"));
        var engine = new CleanupEngine(new PathSafetyService(new WindowsKnownFoldersService(temp.Path)), log);
        var result = new AnalysisResult { Path = protectedFile, Category = CleanupCategory.Temporarios, RiskLevel = RiskLevel.Seguro, CanCleanAutomatically = true, Selected = true };

        var summary = await engine.CleanAsync([result], null, CancellationToken.None);

        Assert.True(File.Exists(protectedFile));
        Assert.True(summary.IgnoredItems >= 1);
        Assert.Contains("Ignorado por segurança", log.Snapshot());
    }

    [Fact]
    public async Task NaoApagaDocumentos()
    {
        using var temp = new TempFolder();
        var document = Path.Combine(temp.Path, "cache", "relatorio.pdf");
        Directory.CreateDirectory(Path.GetDirectoryName(document)!);
        await File.WriteAllTextAsync(document, "documento");
        File.SetLastWriteTime(document, DateTime.Now.AddDays(-10));
        var engine = new CleanupEngine(new PathSafetyService(new WindowsKnownFoldersService(temp.Path)), new LogService(Path.Combine(temp.Path, "logs")));
        var result = new AnalysisResult { Path = document, Category = CleanupCategory.Temporarios, RiskLevel = RiskLevel.Seguro, CanCleanAutomatically = true, Selected = true };

        await engine.CleanAsync([result], null, CancellationToken.None);

        Assert.True(File.Exists(document));
    }

    [Fact]
    public async Task PulaArquivoEmUsoOuAcessoNegado()
    {
        using var temp = new TempFolder();
        var file = Path.Combine(temp.Path, "cache.tmp");
        await File.WriteAllTextAsync(file, "x");
        File.SetLastWriteTime(file, DateTime.Now.AddDays(-10));
        using var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None);
        var engine = new CleanupEngine(new PathSafetyService(new WindowsKnownFoldersService(temp.Path)), new LogService(Path.Combine(temp.Path, "logs")));
        var result = new AnalysisResult { Path = file, Category = CleanupCategory.Temporarios, RiskLevel = RiskLevel.Seguro, CanCleanAutomatically = true, Selected = true };

        var summary = await engine.CleanAsync([result], null, CancellationToken.None);

        Assert.True(File.Exists(file));
        Assert.True(summary.IgnoredItems >= 1 || summary.Errors.Count >= 1);
    }
}
