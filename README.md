# Portimpex Storage Care

**Portimpex Storage Care** é uma ferramenta corporativa Windows para análise e limpeza segura de armazenamento em notebooks Dell da **PORTIMPEX**. O foco da versão inicial é identificar acúmulos de temporários, logs, dumps, caches Windows, caches de navegadores e resíduos de ferramentas Dell como SupportAssist, SupportAssist Remediation, Command Update, Optimizer, Data Vault, PC-Doctor e diretórios relacionados.

> **Aviso de segurança:** o aplicativo foi desenhado para ser conservador. A análise não apaga nada. A limpeza exige pré-visualização e confirmação explícita. Arquivos do OneDrive são protegidos e nunca serão modificados.

## Público-alvo

- Equipe de TI da PORTIMPEX.
- Usuários internos com notebooks Dell Windows acompanhados pela TI.
- Ambientes corporativos que usam OneDrive para arquivos de trabalho.

## Identidade e versão

- Produto: **Portimpex Storage Care**
- Nome interno: `Portimpex.StorageCare`
- Empresa: **PORTIMPEX**
- Versão inicial: **0.1.0**
- Interface, logs e relatórios em português do Brasil.
- Texto obrigatório exibido no app: **made by Murilo Lira**.

## Requisitos

### Para uso do executável

- Windows x64.
- Execução recomendada como administrador.
- O pacote publicado é self-contained, portanto não deve exigir instalação manual do runtime .NET.

### Para desenvolvimento/build local

- Windows com .NET SDK 8.
- WPF exige Windows. Em Linux/macOS, a estrutura pode ser editada, mas o build/publish de WPF deve ser executado no Windows ou pelo GitHub Actions `windows-latest`.

## Como rodar em desenvolvimento

```powershell
dotnet restore
dotnet build -c Release
dotnet run --project src/Portimpex.StorageCare/Portimpex.StorageCare.csproj
```

O manifesto solicita `requireAdministrator`; o Windows deve solicitar elevação ao executar o app publicado.

## Como gerar o .exe localmente

Comando base:

```powershell
dotnet publish src/Portimpex.StorageCare/Portimpex.StorageCare.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
```

Script recomendado:

```powershell
./scripts/publish-win-x64.ps1
```

Saídas esperadas:

- `artifacts/publish/win-x64/Portimpex Storage Care.exe`
- `artifacts/package/Portimpex-Storage-Care-win-x64.zip`
- `artifacts/package/Portimpex-Storage-Care-win-x64/checksums.txt`

## Como baixar o artefato pelo GitHub Actions

1. Abra a aba **Actions** do repositório no GitHub.
2. Execute ou abra o workflow **Build Windows**.
3. Aguarde o job `Build, testes, auditoria e publish win-x64` finalizar.
4. Baixe o artefato chamado **Portimpex-Storage-Care-win-x64**.
5. Extraia o ZIP e execute `Portimpex Storage Care.exe` como administrador.

## Como validar checksum

No PowerShell:

```powershell
Get-FileHash -Algorithm SHA256 "Portimpex Storage Care.exe"
Get-Content .\checksums.txt
```

Compare o hash calculado com o conteúdo de `checksums.txt`.

## O que o app analisa

- Disco `C:` com total, usado, livre e percentual utilizado.
- `%TEMP%`.
- `C:\Windows\Temp`.
- `C:\Windows\SoftwareDistribution\Download`.
- `C:\ProgramData\Microsoft\Windows\DeliveryOptimization`.
- `C:\ProgramData\Microsoft\Windows\WER`.
- `C:\Windows\Logs`.
- `C:\Windows\System32\LogFiles`.
- Lixeira para revisão.
- Caches de Microsoft Edge, Google Chrome e Mozilla Firefox.
- Diretórios Dell suspeitos.
- Arquivos grandes acima de 500 MB.
- Downloads antigos somente para revisão.
- OneDrive somente em linha agregada/protegida.

## Foco em ferramentas Dell

A análise inclui, quando existentes:

- `C:\ProgramData\Dell`
- `C:\ProgramData\Dell\SARemediation`
- `C:\ProgramData\Dell\SupportAssist`
- `C:\ProgramData\Dell\UpdateService`
- `C:\ProgramData\Dell\CommandUpdate`
- `C:\ProgramData\Dell\DellOptimizer`
- `C:\ProgramData\SupportAssist`
- `C:\ProgramData\PCDr`
- `C:\ProgramData\PC-Doctor`
- `C:\Program Files\Dell`
- `C:\Program Files (x86)\Dell`
- `C:\Users\*\AppData\Local\Dell`
- `C:\Users\*\AppData\Local\PCDr`
- `C:\Users\*\AppData\Roaming\Dell`
- `C:\Users\*\AppData\Local\Temp`
- `C:\Users\*\AppData\Local\CrashDumps`

Classificação Dell:

- **Seguro:** logs antigos, dumps antigos, temporários, caches claramente temporários e relatórios de diagnóstico antigos fora de Program Files.
- **Revisar:** pacotes de driver, instaladores, caches de atualização Dell, snapshots/remediation antigos e diretórios grandes de SupportAssist.
- **Não recomendado:** executáveis, DLLs, configurações, serviços ativos, binários em Program Files e componentes do software Dell.

O app **não desinstala**, **não para serviços**, **não altera registro**, **não remove binários ativos** e **não altera configurações Dell**.

## O que o app limpa automaticamente

Somente após confirmação do usuário, e apenas quando classificado como **Seguro**:

- Temporários antigos.
- `C:\Windows\Temp`.
- Cache do Windows Update quando seguro.
- Delivery Optimization Cache.
- Windows Error Reporting antigo.
- `.tmp`, `.dmp` e `.log` antigos em locais seguros.
- Logs/dumps/caches Dell antigos claramente temporários e fora de áreas críticas.

Critérios de segurança:

- Preferência por arquivos com mais de 7 dias.
- Arquivos em uso são pulados.
- Acesso negado é registrado e ignorado.
- Symlinks/junctions suspeitos são pulados.
- Diretórios raiz nunca são apagados.
- O `PathSafetyService` é consultado antes de qualquer exclusão.

## O que o app nunca limpa automaticamente

- OneDrive.
- Desktop / Área de Trabalho.
- Documents / Documentos.
- Pictures / Imagens.
- Videos / Vídeos.
- Music / Músicas.
- Pastas de comércio exterior, importação, exportação, trabalho e pastas corporativas sincronizadas.
- Downloads, salvo se uma versão futura implementar seleção e confirmação separadas.
- `C:\`.
- `C:\Windows`.
- `C:\Program Files`.
- `C:\Program Files (x86)`.
- `C:\Users`.
- `C:\ProgramData` inteiro.
- Qualquer pasta raiz.
- Junction/symlink não validado.
- Extensões: `.doc`, `.docx`, `.xls`, `.xlsx`, `.ppt`, `.pptx`, `.pdf`, `.xml`, `.csv`, `.txt`, `.msg`, `.eml`, `.zip`, `.rar`, `.7z`.

## Política de proteção do OneDrive

Regra absoluta: **o aplicativo nunca apaga, move, modifica, compacta, altera atributos, renomeia ou limpa qualquer arquivo/pasta dentro do OneDrive**.

O app protege caminhos que:

- Contenham `OneDrive` no path.
- Estejam em `%UserProfile%\OneDrive`.
- Estejam em `%UserProfile%\OneDrive - *`.
- Estejam em `%UserProfile%\OneDrive – *`.
- Representem Known Folders redirecionadas para OneDrive.
- Estejam em Desktop, Documents ou Pictures quando protegidos.
- Contenham pastas corporativas sincronizadas.

Mesmo na análise, o OneDrive não é detalhado. No máximo, aparece como **OneDrive protegido**.

## Logs e relatórios

Logs:

```text
%ProgramData%\PortimpexStorageCare\Logs
```

Relatórios:

```text
%ProgramData%\PortimpexStorageCare\Reports
```

Relatórios são gerados em HTML e TXT com:

- Nome, versão, data/hora, computador e usuário.
- Versão do Windows.
- Fabricante, modelo Dell e Service Tag quando possível.
- Resumo do disco C:.
- Top categorias por tamanho.
- Diretórios suspeitos.
- Arquivos grandes acima de 500 MB.
- Itens Dell encontrados.
- Itens OneDrive protegidos.
- Itens limpos, ignorados e erros.
- Possíveis causas e recomendações para TI.

## Auditoria e CI/CD

Workflow principal:

- `.github/workflows/build-windows.yml`

Ele executa em `windows-latest`:

- `dotnet restore`
- `dotnet build -c Release`
- `dotnet test -c Release`
- `dotnet list package --vulnerable --include-transitive`
- `dotnet list package --deprecated`
- `dotnet format --verify-no-changes` quando disponível
- varredura básica de segredos/pendência crítica
- publish win-x64 self-contained single-file
- checksum SHA256
- ZIP e upload do artefato **Portimpex-Storage-Care-win-x64**
- relatório `artifacts/audit/security-audit.txt`

Workflow CodeQL:

- `.github/workflows/codeql.yml`

O CodeQL está configurado para C#. Em repositórios privados/organizações, pode ser necessário habilitar GitHub Advanced Security ou permissões equivalentes.

## Scripts úteis

```powershell
./scripts/build.ps1
./scripts/test.ps1
./scripts/audit.ps1
./scripts/publish-win-x64.ps1
```

Os scripts usam comandos `dotnet`, geram artefatos locais e não executam ações destrutivas fora da pasta de build/artefatos.

## Estrutura do projeto

```text
src/Portimpex.StorageCare/
  Models/
  Services/
  Utilities/
  ViewModels/
  App.xaml
  MainWindow.xaml
  app.manifest

tests/Portimpex.StorageCare.Tests/
  PathSafetyServiceTests.cs
  CleanupEngineTests.cs
  FileSizeFormatterTests.cs
  ReportGeneratorTests.cs
  DellArtifactDetectorTests.cs
  StorageClassificationTests.cs

.github/workflows/
  build-windows.yml
  codeql.yml

scripts/
  build.ps1
  test.ps1
  audit.ps1
  publish-win-x64.ps1
```

## Limitações conhecidas

- O build local de WPF exige Windows; em Linux este repositório pode ser editado, mas `dotnet build`/`publish` do WPF deve rodar no Windows ou no GitHub Actions.
- A logo anexada não estava disponível no ambiente de execução. Para manter a criação de PR compatível no Codex, a versão inicial usa uma marca visual em XAML no cabeçalho; após o merge, a TI pode adicionar a logo oficial em `src/Portimpex.StorageCare/Assets/logo.png` e reativar o recurso no `.csproj`, se desejar.
- A primeira versão não limpa histórico de navegador, cookies, senhas, favoritos, perfis ou Downloads.
- O Service Tag/Modelo Dell depende de consulta `wmic`; se o comando falhar, o relatório continua com valores “Não identificado”.
- O ícone `.ico` do executável não foi gerado nesta versão; o asset PNG está pronto para futura conversão.

## Próximos passos recomendados para TI

1. Testar em um notebook Dell piloto com OneDrive corporativo.
2. Validar relatório antes de habilitar limpeza para usuários finais.
3. Revisar política do Dell SupportAssist e retenção de logs/remediation.
4. Validar OneDrive Files On-Demand.
5. Coletar logs/relatórios de máquinas com crescimento recorrente.
6. Adicionar a logo oficial final como asset binário após o merge, se o fluxo de PR permitir, e gerar ícone `.ico`.
