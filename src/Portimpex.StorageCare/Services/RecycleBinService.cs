using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class RecycleBinService
{
    public AnalysisResult Analyze() => new()
    {
        Category = CleanupCategory.DownloadsRevisar,
        Subcategory = "Lixeira",
        Path = @"C:\$Recycle.Bin",
        RiskLevel = RiskLevel.Revisar,
        ClassificationReason = "A lixeira é listada para revisão; esta versão não esvazia a lixeira automaticamente.",
        CanCleanAutomatically = false
    };
}
