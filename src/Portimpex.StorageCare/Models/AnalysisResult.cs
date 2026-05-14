using System.ComponentModel;
using Portimpex.StorageCare.Utilities;

namespace Portimpex.StorageCare.Models;

public sealed class AnalysisResult : INotifyPropertyChanged
{
    private bool _selected;
    public CleanupCategory Category { get; set; }
    public string CategoryText => Category.ToString();
    public string Subcategory { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string SizeText => FileSizeFormatter.Format(SizeBytes);
    public int FileCount { get; set; }
    public DateTimeOffset? MostRecentFile { get; set; }
    public double? AverageAgeDays { get; set; }
    public RiskLevel RiskLevel { get; set; }
    public string ClassificationReason { get; set; } = string.Empty;
    public bool CanCleanAutomatically { get; set; }
    public bool Selected { get => _selected; set { _selected = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected))); } }
    public event PropertyChangedEventHandler? PropertyChanged;
}
