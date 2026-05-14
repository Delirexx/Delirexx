namespace Portimpex.StorageCare.Models;

public sealed record CleanupItem(string Path, CleanupCategory Category, long SizeBytes, bool IsDirectory);
