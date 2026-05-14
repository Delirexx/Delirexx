namespace Portimpex.StorageCare.Models;

public sealed class CleanupSummary
{
    public long BytesFreed { get; set; }
    public int RemovedFiles { get; set; }
    public int IgnoredItems { get; set; }
    public List<string> RemovedPaths { get; } = [];
    public List<string> IgnoredPaths { get; } = [];
    public List<string> Errors { get; } = [];
}
