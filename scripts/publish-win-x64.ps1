$ErrorActionPreference = 'Stop'
$project = "src/Portimpex.StorageCare/Portimpex.StorageCare.csproj"
$publishDir = "artifacts/publish/win-x64"
$packageDir = "artifacts/package/Portimpex-Storage-Care-win-x64"
Remove-Item -Recurse -Force $publishDir,$packageDir -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $publishDir,$packageDir | Out-Null
dotnet publish $project -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:PublishDir=$publishDir
Copy-Item "$publishDir/*" $packageDir -Recurse -Force
$exe = Join-Path $packageDir "Portimpex Storage Care.exe"
$hash = Get-FileHash -Algorithm SHA256 $exe
"$($hash.Hash)  Portimpex Storage Care.exe" | Out-File (Join-Path $packageDir "checksums.txt") -Encoding ascii
if (Test-Path "artifacts/audit/security-audit.txt") { Copy-Item "artifacts/audit/security-audit.txt" $packageDir -Force }
Compress-Archive -Path "$packageDir/*" -DestinationPath "artifacts/package/Portimpex-Storage-Care-win-x64.zip" -Force
Write-Host "Pacote gerado em artifacts/package/Portimpex-Storage-Care-win-x64.zip"
