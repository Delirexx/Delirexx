using System.Diagnostics;
using Portimpex.StorageCare.Models;

namespace Portimpex.StorageCare.Services;

public sealed class SystemInfoProvider
{
    private readonly LogService? _log;
    public SystemInfoProvider(LogService? log = null) => _log = log;

    public SystemInfo Get()
    {
        var info = new SystemInfo();
        if (!OperatingSystem.IsWindows()) return info;
        info.Manufacturer = QueryWmic("computersystem", "manufacturer") ?? info.Manufacturer;
        info.Model = QueryWmic("computersystem", "model") ?? info.Model;
        info.ServiceTag = QueryWmic("bios", "serialnumber") ?? info.ServiceTag;
        return info;
    }

    private string? QueryWmic(string alias, string property)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("wmic", $"{alias} get {property} /value") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true });
            var output = p?.StandardOutput.ReadToEnd();
            p?.WaitForExit(2500);
            var line = output?.Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(l => l.Contains('=', StringComparison.Ordinal));
            return line?.Split('=', 2)[1].Trim();
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
        {
            _log?.Warning($"Consulta WMI/CIM falhou e foi ignorada: {ex.Message}");
            return null;
        }
    }
}
