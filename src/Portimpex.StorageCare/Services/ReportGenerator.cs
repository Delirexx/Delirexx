using System.Net;
using System.Reflection;
using System.Text;
using Portimpex.StorageCare.Models;
using Portimpex.StorageCare.Utilities;

namespace Portimpex.StorageCare.Services;

public sealed class ReportGenerator
{
    private readonly string _reportDirectory;
    public ReportGenerator(string? reportDirectory = null)
    {
        _reportDirectory = reportDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "PortimpexStorageCare", "Reports");
        Directory.CreateDirectory(_reportDirectory);
    }

    public (string HtmlPath, string TextPath) Generate(IEnumerable<AnalysisResult> results, DiskSummary disk, SystemInfo system, CleanupSummary? cleanup = null)
    {
        var stamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss");
        var html = Path.Combine(_reportDirectory, $"relatorio-storage-care-{stamp}.html");
        var txt = Path.Combine(_reportDirectory, $"relatorio-storage-care-{stamp}.txt");
        var list = results.ToList();
        File.WriteAllText(html, BuildHtml(list, disk, system, cleanup), Encoding.UTF8);
        File.WriteAllText(txt, BuildText(list, disk, system, cleanup), Encoding.UTF8);
        return (html, txt);
    }

    private static string BuildHtml(List<AnalysisResult> results, DiskSummary disk, SystemInfo system, CleanupSummary? cleanup)
    {
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "0.1.0";
        var rows = string.Join("", results.Take(100).Select(r => $"<tr><td>{E(r.Subcategory)}</td><td>{E(r.Path)}</td><td>{FileSizeFormatter.Format(r.SizeBytes)}</td><td>{r.FileCount}</td><td>{r.RiskLevel}</td><td>{E(r.ClassificationReason)}</td></tr>"));
        return $"""
<!doctype html><html lang="pt-BR"><head><meta charset="utf-8"><title>Portimpex Storage Care</title><style>body{{font-family:Segoe UI,Arial;background:#050505;color:#F4F7FA}}main{{max-width:1100px;margin:auto}}table{{width:100%;border-collapse:collapse;background:#F4F7FA;color:#050505}}th{{background:#37699C;color:#fff}}td,th{{padding:8px;border:1px solid #D8DEE8}}h1,h2{{color:#D8DEE8}}.warn{{color:#EF3038;font-weight:bold}}</style></head><body><main>
<h1>Portimpex Storage Care</h1><p>Versão {E(version)} - {DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}</p><p>made by Murilo Lira</p>
<h2>Sistema</h2><p>Computador: {E(system.ComputerName)} | Usuário: {E(system.UserName)} | Windows: {E(system.WindowsVersion)} | Fabricante: {E(system.Manufacturer)} | Modelo Dell: {E(system.Model)} | Service Tag: {E(system.ServiceTag)}</p>
<h2>Disco C:</h2><p>Total: {disk.TotalText} | Usado: {disk.UsedText} | Livre: {disk.FreeText} | Percentual utilizado: {disk.UsedPercentText}</p>
<p class="warn">Arquivos do OneDrive são protegidos e nunca serão modificados.</p>
<h2>Top categorias por tamanho e diretórios suspeitos</h2><table><tr><th>Categoria</th><th>Caminho</th><th>Tamanho</th><th>Arquivos</th><th>Risco</th><th>Motivo</th></tr>{rows}</table>
<h2>Itens Dell encontrados</h2><p>{results.Count(r => r.Subcategory.Contains("Dell", StringComparison.OrdinalIgnoreCase))} itens/diretórios Dell identificados para análise.</p>
<h2>Itens OneDrive protegidos</h2><p>{results.Count(r => r.RiskLevel == RiskLevel.Protegido || r.Category == CleanupCategory.OneDriveProtegido)} itens protegidos/agregados.</p>
<h2>Itens limpos e ignorados</h2><p>Removidos: {cleanup?.RemovedFiles ?? 0}; Liberado: {FileSizeFormatter.Format(cleanup?.BytesFreed ?? 0)}; Ignorados: {cleanup?.IgnoredItems ?? 0}</p>
<h2>Possíveis causas</h2><ul><li>Dell SupportAssist acumulando logs/backups</li><li>Dell remediation snapshots</li><li>PC-Doctor/Dell Diagnostics</li><li>Windows Update cache</li><li>Delivery Optimization</li><li>Windows Error Reporting</li><li>Dumps</li><li>Cache de navegador</li><li>Temporários acumulados</li><li>Downloads antigos</li></ul>
<h2>Recomendações</h2><ul><li>Revisar política do Dell SupportAssist.</li><li>Revisar retenção de logs Dell.</li><li>Verificar Dell SupportAssist Remediation.</li><li>Revisar cache de Windows Update.</li><li>Validar OneDrive Files On-Demand.</li><li>Abrir chamado de TI se o crescimento voltar após limpeza.</li></ul>
</main></body></html>
""";
    }

    private static string BuildText(List<AnalysisResult> results, DiskSummary disk, SystemInfo system, CleanupSummary? cleanup)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Portimpex Storage Care");
        sb.AppendLine("made by Murilo Lira");
        sb.AppendLine($"Data e hora: {DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss}");
        sb.AppendLine($"Computador: {system.ComputerName}; Usuário: {system.UserName}; Windows: {system.WindowsVersion}; Fabricante: {system.Manufacturer}; Modelo Dell: {system.Model}; Service Tag: {system.ServiceTag}");
        sb.AppendLine($"Disco C: total {disk.TotalText}, usado {disk.UsedText}, livre {disk.FreeText}, utilizado {disk.UsedPercentText}");
        sb.AppendLine("OneDrive protegido: Arquivos do OneDrive são protegidos e nunca serão modificados.");
        sb.AppendLine("Top categorias por tamanho / Top diretórios suspeitos / Top arquivos grandes acima de 500 MB:");
        foreach (var r in results.Take(100)) sb.AppendLine($"- {r.Category} | {r.Subcategory} | {r.Path} | {r.SizeText} | {r.FileCount} arquivos | {r.RiskLevel} | {r.ClassificationReason}");
        sb.AppendLine($"Itens Dell encontrados: {results.Count(r => r.Subcategory.Contains("Dell", StringComparison.OrdinalIgnoreCase))}");
        sb.AppendLine($"Itens OneDrive protegidos: {results.Count(r => r.RiskLevel == RiskLevel.Protegido || r.Category == CleanupCategory.OneDriveProtegido)}");
        sb.AppendLine($"Itens limpos: {cleanup?.RemovedFiles ?? 0}; Itens ignorados: {cleanup?.IgnoredItems ?? 0}; Tamanho liberado: {FileSizeFormatter.Format(cleanup?.BytesFreed ?? 0)}");
        sb.AppendLine("Possíveis causas: Dell SupportAssist acumulando logs/backups; Dell remediation snapshots; PC-Doctor/Dell Diagnostics; Windows Update cache; Delivery Optimization; Windows Error Reporting; dumps; cache de navegador; temporários acumulados; Downloads antigos.");
        sb.AppendLine("Recomendações: revisar política do Dell SupportAssist; revisar retenção de logs Dell; verificar Dell SupportAssist Remediation; revisar cache de Windows Update; validar OneDrive Files On-Demand; abrir chamado de TI se o crescimento voltar após limpeza.");
        return sb.ToString();
    }

    private static string E(string value) => WebUtility.HtmlEncode(value);
}
