$ErrorActionPreference = 'Continue'
New-Item -ItemType Directory -Force -Path artifacts/audit | Out-Null
$report = "artifacts/audit/security-audit.txt"
"Portimpex Storage Care - relatório de auditoria" | Out-File $report -Encoding utf8
"Data/hora: $(Get-Date -Format o)" | Tee-Object -FilePath $report -Append
"Commit SHA: $(git rev-parse HEAD 2>$null)" | Tee-Object -FilePath $report -Append
"" | Tee-Object -FilePath $report -Append
"== Pacotes vulneráveis ==" | Tee-Object -FilePath $report -Append
dotnet list package --vulnerable --include-transitive 2>&1 | Tee-Object -FilePath $report -Append
"== Pacotes obsoletos ==" | Tee-Object -FilePath $report -Append
dotnet list package --deprecated 2>&1 | Tee-Object -FilePath $report -Append
"== dotnet format --verify-no-changes ==" | Tee-Object -FilePath $report -Append
dotnet format --verify-no-changes --verbosity minimal 2>&1 | Tee-Object -FilePath $report -Append
"== Varredura básica de segredos/pendência crítica ==" | Tee-Object -FilePath $report -Append
$pattern = ("TO"+"DO CRITICO") + "|" + ("TO"+"DO CRÍTICO") + "|password\s*=|api[_-]?key\s*=|secret\s*="
$matches = Select-String -Path (Get-ChildItem -Recurse -File -Include *.cs,*.xaml,*.ps1,*.yml,*.yaml,*.md | Where-Object { $_.FullName -notmatch '\\(bin|obj|artifacts)\\' }).FullName -Pattern $pattern -CaseSensitive:$false
if ($matches) { $matches | Tee-Object -FilePath $report -Append; exit 1 }
"Nenhum segredo ou pendência crítica encontrado pela varredura básica." | Tee-Object -FilePath $report -Append
"Status final: auditoria local concluída." | Tee-Object -FilePath $report -Append
