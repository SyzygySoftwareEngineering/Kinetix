$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$publishDir = Join-Path $projectRoot 'artifacts\publish'
$installerDir = Join-Path $projectRoot 'artifacts\installer'
$project = Join-Path $projectRoot 'src\Kinetix.App\Kinetix.App.csproj'
$script = Join-Path $projectRoot 'installer\Kinetix.iss'

$compilerCandidates = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe')
)
$compiler = $compilerCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) {
    throw 'Inno Setup 6 is required. Install JRSoftware.InnoSetup with winget.'
}

New-Item -ItemType Directory -Force -Path $publishDir, $installerDir | Out-Null
dotnet publish $project -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'The .NET publish failed.' }

& $compiler '/Qp' $script
if ($LASTEXITCODE -ne 0) { throw 'The installer build failed.' }

$installer = Join-Path $installerDir 'Kinetix-Setup.exe'
if (-not (Test-Path -LiteralPath $installer)) { throw 'Installer output was not found.' }
$hash = (Get-FileHash -LiteralPath $installer -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath (Join-Path $installerDir 'Kinetix-Setup.exe.sha256') -Value "$hash  Kinetix-Setup.exe" -Encoding ascii
Write-Output "Built: $installer"
Write-Output "SHA-256: $hash"
