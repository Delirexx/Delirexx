using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Services;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class ReportGeneratorTests
{
    [Fact]
    public void GeraRelatorioComDadosPrincipaisOneDriveDellERecomendacoes()
    {
        using var temp = new TempFolder();
        var generator = new ReportGenerator(temp.Path);
        var results = new[]
        {
            new AnalysisResult { Subcategory = "OneDrive protegido", Path = "OneDrive protegido", RiskLevel = RiskLevel.Protegido, Category = CleanupCategory.OneDriveProtegido, ClassificationReason = "protegido" },
            new AnalysisResult { Subcategory = "Dell", Path = @"C:\ProgramData\Dell", RiskLevel = RiskLevel.Revisar, Category = CleanupCategory.DellRevisar, ClassificationReason = "Dell" }
        };

        var report = generator.Generate(results, new DiskSummary { TotalBytes = 1024, FreeBytes = 512 }, new SystemInfo { Manufacturer = "Dell", Model = "Latitude" });
        var html = File.ReadAllText(report.HtmlPath);
        var txt = File.ReadAllText(report.TextPath);

        Assert.Contains("Portimpex Storage Care", html);
        Assert.Contains("OneDrive", txt);
        Assert.Contains("Dell", txt);
        Assert.Contains("Recomendações", html);
    }
}
