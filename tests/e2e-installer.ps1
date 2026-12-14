param(
    [string]$SetupPath,
    [string]$UninstallerPath
)

$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
if (-not $SetupPath) { $SetupPath = Join-Path $root 'artifacts\setup\Brosshair-Setup.exe' }
if (-not $UninstallerPath) { $UninstallerPath = Join-Path $root 'artifacts\setup\Brosshair-Uninstall.exe' }

if (-not (Test-Path $SetupPath)) { throw "Setup not found: $SetupPath" }
if (-not (Test-Path $UninstallerPath)) { throw "Uninstaller not found: $UninstallerPath" }

$keyPath = 'HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Brosshair'
$keyPsPath = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Brosshair'
$work = Join-Path ([IO.Path]::GetTempPath()) ('BrosshairE2E-' + [guid]::NewGuid().ToString('N'))
$install = Join-Path $work 'app'
$other = Join-Path $work 'other'
$backup = Join-Path $work 'registry-backup.reg'

New-Item -ItemType Directory -Force -Path $work | Out-Null

$hadKey = Test-Path $keyPsPath
if ($hadKey) {
    & reg.exe export $keyPath $backup /y | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not back up the existing Brosshair registry key.' }
}

function Assert-True {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw "FAIL: $Message" }
    Write-Host "PASS: $Message"
}

function Assert-Exit {
    param([int]$Actual, [int]$Expected, [string]$Message)
    Assert-True ($Actual -eq $Expected) "$Message (exit=$Actual, expected=$Expected)"
}

function Invoke-Exe {
    param([string]$File, [string[]]$Arguments)
    $process = Start-Process -FilePath $File -ArgumentList $Arguments -Wait -PassThru
    return $process.ExitCode
}

function Get-InstallLocation {
    if (-not (Test-Path $keyPsPath)) { return $null }
    return (Get-ItemProperty -Path $keyPsPath -Name InstallLocation -ErrorAction SilentlyContinue).InstallLocation
}

try {
    New-Item -ItemType Directory -Force -Path $other | Out-Null
    Set-Content -Path (Join-Path $other 'Brosshair.exe') -Value 'fake'
    Set-Content -Path (Join-Path $other 'Brosshair-Uninstall.exe') -Value 'fake'
    Set-Content -Path (Join-Path $other 'user.txt') -Value 'keep'

    Write-Host "`n== Install (/S /DIR /NODESKTOP /NOSTARTMENU /NOLAUNCH) =="
    $code = Invoke-Exe $SetupPath @('/S', "/DIR=`"$install`"", '/NODESKTOP', '/NOSTARTMENU', '/NOLAUNCH')
    Assert-Exit $code 0 'silent install'
    Assert-True (Test-Path (Join-Path $install 'Brosshair.exe')) 'Brosshair.exe installed'
    Assert-True (Test-Path (Join-Path $install 'Brosshair-Uninstall.exe')) 'uninstaller installed'
    Assert-True (Test-Path (Join-Path $install 'install-manifest.txt')) 'install manifest written'
    Assert-True ((Get-InstallLocation) -eq $install) '/DIR honoured in the registry'
    $launched = @(Get-CimInstance Win32_Process -Filter "Name='Brosshair.exe'" |
        Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($install, [StringComparison]::OrdinalIgnoreCase) })
    Assert-True ($launched.Count -eq 0) '/NOLAUNCH did not start the app'

    Write-Host "`n== Update (install again over the same folder) =="
    $code = Invoke-Exe $SetupPath @('/S', "/DIR=`"$install`"", '/NODESKTOP', '/NOSTARTMENU', '/NOLAUNCH')
    Assert-Exit $code 0 'silent update'
    Assert-True ((Get-InstallLocation) -eq $install) 'update kept the install location'

    Write-Host "`n== /FROM must not delete an unrelated folder =="
    $code = Invoke-Exe $UninstallerPath @('/S', "/FROM=`"$other`"")
    Assert-Exit $code 2 '/FROM mismatch refused'
    Assert-True (Test-Path (Join-Path $other 'user.txt')) 'unrelated folder untouched'

    Write-Host "`n== Uninstall through Setup /UNINSTALL =="
    $code = Invoke-Exe $SetupPath @('/S', '/UNINSTALL', '/KEEPDATA')
    Assert-Exit $code 0 'setup /UNINSTALL'
    Assert-True (-not (Test-Path $keyPsPath)) 'registry entry removed'
    Assert-True (-not (Test-Path $install)) 'install folder removed'

    Write-Host "`n== Reinstall then legacy uninstall (no manifest) =="
    $code = Invoke-Exe $SetupPath @('/S', "/DIR=`"$install`"", '/NODESKTOP', '/NOSTARTMENU', '/NOLAUNCH')
    Assert-Exit $code 0 'reinstall'
    $userFile = Join-Path $install 'user-notes.txt'
    Set-Content -Path $userFile -Value 'do not delete'
    Remove-Item -Force (Join-Path $install 'install-manifest.txt')
    $installedUninstaller = Join-Path $install 'Brosshair-Uninstall.exe'
    $code = Invoke-Exe $installedUninstaller @('/S', '/KEEPDATA', "/FROM=`"$install`"")
    Assert-Exit $code 0 'installed uninstaller with matching /FROM'
    Assert-True (-not (Test-Path $keyPsPath)) 'registry entry removed by uninstaller'
    Assert-True (Test-Path $userFile) 'legacy uninstall preserved the user file'
    Assert-True (-not (Test-Path (Join-Path $install 'Brosshair.exe'))) 'legacy uninstall removed the app executable'
    Write-Host ("INFO: running uninstaller left on disk: " + (Test-Path $installedUninstaller))

    Write-Host "`n== Reinstall then legacy uninstall through Setup /UNINSTALL =="
    $code = Invoke-Exe $SetupPath @('/S', "/DIR=`"$install`"", '/NODESKTOP', '/NOSTARTMENU', '/NOLAUNCH')
    Assert-Exit $code 0 'reinstall for setup legacy uninstall'
    $userFile2 = Join-Path $install 'user-notes-2.txt'
    Set-Content -Path $userFile2 -Value 'do not delete'
    Remove-Item -Force (Join-Path $install 'install-manifest.txt')
    $code = Invoke-Exe $SetupPath @('/S', '/UNINSTALL', '/KEEPDATA')
    Assert-Exit $code 0 'setup /UNINSTALL on a legacy install'
    Assert-True (-not (Test-Path $keyPsPath)) 'registry entry removed by setup legacy uninstall'
    Assert-True (Test-Path $userFile2) 'setup legacy uninstall preserved the user file'
    Assert-True (-not (Test-Path (Join-Path $install 'Brosshair.Core.dll'))) 'setup legacy uninstall removed payload files'

    Write-Host "`n== Uninstaller without registration must fail =="
    $code = Invoke-Exe $UninstallerPath @('/S')
    Assert-Exit $code 2 'unregistered uninstall refused'

    Write-Host "`nAll end-to-end checks passed."
}
finally {
    if (Test-Path $keyPsPath) {
        Remove-Item -Path $keyPsPath -Recurse -Force -ErrorAction SilentlyContinue
    }

    if ($hadKey -and (Test-Path $backup)) {
        & reg.exe import $backup | Out-Null
        if ($LASTEXITCODE -ne 0) { Write-Warning 'The original Brosshair registry key could not be restored.' }
        else { Write-Host 'Original Brosshair registry key restored.' }
    }

    Start-Sleep -Milliseconds 300
    Remove-Item -Path $work -Recurse -Force -ErrorAction SilentlyContinue
}
