using Portimpex.StorageCare.Services;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class PathSafetyServiceTests
{
    private readonly PathSafetyService _service = new(new WindowsKnownFoldersService(@"C:\Users\Teste"));

    [Theory]
    [InlineData(@"C:\Users\Teste\OneDrive\arquivo.pdf")]
    [InlineData(@"C:\Users\Teste\OneDrive - PORTIMPEX\Contrato.xlsx")]
    [InlineData(@"C:\Users\Teste\OneDrive – PORTIMPEX\Documento.docx")]
    public void BloqueiaCaminhosOneDrive(string path) => Assert.True(_service.IsProtectedPath(path));

    [Theory]
    [InlineData(@"C:\Windows")]
    [InlineData(@"C:\Program Files")]
    [InlineData(@"C:\Program Files (x86)")]
    [InlineData(@"C:\Users")]
    [InlineData(@"C:\ProgramData")]
    public void BloqueiaPastasCriticas(string path) => Assert.True(_service.IsProtectedPath(path));

    [Theory]
    [InlineData(@"C:\Users\Teste\Desktop\x.tmp")]
    [InlineData(@"C:\Users\Teste\Documents\x.tmp")]
    [InlineData(@"C:\Users\Teste\Pictures\x.tmp")]
    public void BloqueiaKnownFoldersDeUsuario(string path) => Assert.True(_service.IsProtectedPath(path));

    [Fact]
    public void PermiteDiretorioTempIsoladoEmTeste()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "cache.tmp");
        Assert.False(_service.IsOneDrivePath(path));
        Assert.False(_service.IsCriticalSystemPath(path));
    }
}
