param(
    [string]$Configuration = 'Release',
    [switch]$SkipPublish,
    [string]$SignThumbprint,
    [string]$SignPfx,
    [string]$SignPfxPassword = $env:BROSSHAIR_PFX_PASSWORD,
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    [string]$SignToolPath
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$appProject = Join-Path $root 'src\Brosshair.App\Brosshair.App.csproj'
$publishDir = Join-Path $root 'artifacts\publish\win-x64'
$payloadDir = Join-Path $root 'artifacts\payload'
$payloadZip = Join-Path $payloadDir 'Brosshair-Windows-x64.zip'
$setupOut = Join-Path $root 'artifacts\setup'
$uninstallerProject = Join-Path $PSScriptRoot 'Brosshair.Uninstall\Brosshair.Uninstall.csproj'
$setupProject = Join-Path $PSScriptRoot 'Brosshair.Setup\Brosshair.Setup.csproj'

$signingEnabled = -not [string]::IsNullOrWhiteSpace($SignThumbprint) -or -not [string]::IsNullOrWhiteSpace($SignPfx)
$signtool = $null

if ($signingEnabled) {
    if ($SignToolPath) {
        $signtool = $SignToolPath
    } else {
        $command = Get-Command signtool.exe -ErrorAction SilentlyContinue
        if ($command) {
            $signtool = $command.Source
        } else {
            $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
            if (Test-Path $kits) {
                $signtool = Get-ChildItem $kits -Recurse -Filter signtool.exe -ErrorAction SilentlyContinue |
                    Where-Object { $_.FullName -match '\\x64\\' } |
                    Sort-Object FullName -Descending |
                    Select-Object -First 1 -ExpandProperty FullName
            }
        }
    }

    if (-not $signtool -or -not (Test-Path $signtool)) {
        throw 'signtool.exe bulunamadı. Windows SDK kurun veya -SignToolPath verin.'
    }
}

function Invoke-Sign {
    param([string]$File)

    if (-not $signingEnabled) { return }

    Write-Host "Signing $File..."
    $certArgs = if ($SignThumbprint) {
        @('/sha1', $SignThumbprint)
    } else {
        @('/f', $SignPfx) + $(if ($SignPfxPassword) { @('/p', $SignPfxPassword) } else { @() })
    }

    $signArgs = @('sign', '/fd', 'SHA256', '/tr', $TimestampUrl, '/td', 'SHA256') + $certArgs + @($File)
    & $signtool @signArgs
    if ($LASTEXITCODE -ne 0) { throw "İmzalama başarısız: $File" }

    & $signtool verify /pa $File
    if ($LASTEXITCODE -ne 0) { throw "İmza doğrulanamadı: $File" }
}

if (-not $SkipPublish) {
    Write-Host 'Publishing Brosshair (Release, win-x64, self-contained)...'
    dotnet publish $appProject -c $Configuration -r win-x64 --self-contained true -o $publishDir --nologo
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
}

if (-not (Test-Path (Join-Path $publishDir 'Brosshair.exe'))) {
    throw "Published app not found in $publishDir. Run without -SkipPublish first."
}

# The app is signed before the payload is packed: the Setup embeds its hash and would otherwise
# reject the installed executable.
Invoke-Sign (Join-Path $publishDir 'Brosshair.exe')

Write-Host 'Packing the portable payload...'
New-Item -ItemType Directory -Force -Path $payloadDir | Out-Null
if (Test-Path $payloadZip) { Remove-Item $payloadZip -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $publishDir, $payloadZip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

Write-Host 'Collecting the legacy payload file list...'
$legacyList = Join-Path $payloadDir 'legacy-files.txt'
Get-ChildItem -Path $publishDir -Recurse -File |
    ForEach-Object { $_.FullName.Substring($publishDir.Length + 1) } |
    Sort-Object |
    Set-Content -Path $legacyList -Encoding UTF8

Write-Host 'Building the uninstaller...'
dotnet build $uninstallerProject -c $Configuration --nologo "-p:LegacyPayloadList=$legacyList"
if ($LASTEXITCODE -ne 0) { throw 'Uninstaller build failed.' }
$uninstaller = Join-Path $PSScriptRoot "Brosshair.Uninstall\bin\$Configuration\net48\Brosshair-Uninstall.exe"

# Signed before the Setup build so the embedded SHA-256 matches the shipped uninstaller.
Invoke-Sign $uninstaller

Write-Host 'Building the setup executable...'
dotnet build $setupProject -c $Configuration --nologo "-p:PayloadZip=$payloadZip" "-p:UninstallerExe=$uninstaller" "-p:LegacyPayloadList=$legacyList"
if ($LASTEXITCODE -ne 0) { throw 'Setup build failed.' }
$setup = Join-Path $PSScriptRoot "Brosshair.Setup\bin\$Configuration\net48\Brosshair-Setup.exe"

Invoke-Sign $setup

New-Item -ItemType Directory -Force -Path $setupOut | Out-Null
Copy-Item $setup (Join-Path $setupOut 'Brosshair-Setup.exe') -Force
Copy-Item $uninstaller (Join-Path $setupOut 'Brosshair-Uninstall.exe') -Force

Write-Host 'Writing SHA-256 reports...'
foreach ($name in @('Brosshair-Setup.exe', 'Brosshair-Uninstall.exe')) {
    $file = Join-Path $setupOut $name
    $hash = (Get-FileHash $file -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $name" | Set-Content -Path "$file.sha256" -Encoding Ascii
}

$payloadHash = (Get-FileHash $payloadZip -Algorithm SHA256).Hash.ToLowerInvariant()
"$payloadHash  $(Split-Path $payloadZip -Leaf)" | Set-Content -Path "$payloadZip.sha256" -Encoding Ascii

Write-Host 'Done:'
Get-ChildItem $setupOut | Select-Object Name, @{n = 'MB'; e = { [math]::Round($_.Length / 1MB, 2) } }
