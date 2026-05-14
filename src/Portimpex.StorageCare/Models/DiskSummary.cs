using Portimpex.StorageCare.Utilities;

namespace Portimpex.StorageCare.Models;

public sealed class DiskSummary
{
    public long TotalBytes { get; set; }
    public long FreeBytes { get; set; }
    public long UsedBytes => Math.Max(0, TotalBytes - FreeBytes);
    public double UsedPercent => TotalBytes <= 0 ? 0 : (double)UsedBytes / TotalBytes * 100;
    public string TotalText => FileSizeFormatter.Format(TotalBytes);
    public string FreeText => FileSizeFormatter.Format(FreeBytes);
    public string UsedText => FileSizeFormatter.Format(UsedBytes);
    public string UsedPercentText => $"{UsedPercent:N1}%";
}
