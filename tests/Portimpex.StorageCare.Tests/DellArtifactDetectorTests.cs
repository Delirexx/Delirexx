using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Services;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class DellArtifactDetectorTests
{
    private readonly DellArtifactDetector _detector = new();

    [Fact] public void ClassificaLogsAntigosComoSeguro() => Assert.Equal(RiskLevel.Seguro, _detector.Classify(@"C:\ProgramData\Dell\SupportAssist\logs\old.log", 10, 1, DateTimeOffset.Now.AddDays(-30)).RiskLevel);
    [Fact] public void ClassificaDumpsAntigosComoSeguroOuRevisar() => Assert.Contains(_detector.Classify(@"C:\ProgramData\Dell\dumps\crash.dmp", 10, 1, DateTimeOffset.Now.AddDays(-30)).RiskLevel, new[] { RiskLevel.Seguro, RiskLevel.Revisar });
    [Theory]
    [InlineData(@"C:\ProgramData\Dell\tool.exe")]
    [InlineData(@"C:\ProgramData\Dell\lib.dll")]
    public void ClassificaExecutaveisDllComoNaoRecomendado(string path) => Assert.Equal(RiskLevel.NaoRecomendado, _detector.Classify(path).RiskLevel);
    [Fact] public void ClassificaProgramFilesDellComoNaoRecomendado() => Assert.False(_detector.Classify(@"C:\Program Files\Dell", 100, 2).CanCleanAutomatically);
}
