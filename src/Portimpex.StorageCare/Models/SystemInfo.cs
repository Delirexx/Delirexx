namespace Portimpex.StorageCare.Models;

public sealed class SystemInfo
{
    public string ComputerName { get; set; } = Environment.MachineName;
    public string UserName { get; set; } = Environment.UserName;
    public string WindowsVersion { get; set; } = Environment.OSVersion.VersionString;
    public string Manufacturer { get; set; } = "Não identificado";
    public string Model { get; set; } = "Não identificado";
    public string ServiceTag { get; set; } = "Não identificado";
}
