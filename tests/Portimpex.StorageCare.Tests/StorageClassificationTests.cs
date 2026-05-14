using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Services;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class StorageClassificationTests
{
    [Fact]
    public void DellProgramFilesNuncaEhLimpezaAutomatica()
    {
        var result = new DellArtifactDetector().Classify(@"C:\Program Files\Dell\SupportAssist\svc.exe");
        Assert.Equal(RiskLevel.NaoRecomendado, result.RiskLevel);
        Assert.False(result.CanCleanAutomatically);
    }
}
