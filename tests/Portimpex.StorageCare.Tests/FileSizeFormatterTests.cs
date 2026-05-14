using Portimpex.StorageCare.Utilities;
using Xunit;

namespace Portimpex.StorageCare.Tests;

public sealed class FileSizeFormatterTests
{
    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1073741824, "1 GB")]
    public void FormataUnidadesCorretamente(long bytes, string expected) => Assert.Equal(expected, FileSizeFormatter.Format(bytes));
}
