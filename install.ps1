$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if (-not (Test-Path 'Skerry.exe')) { throw 'Skerry.exe is not here. Run this from the extracted Skerry-app download.' }

$dir = Join-Path $env:LOCALAPPDATA 'Programs\Skerry'
Get-Process Skerry -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill(); $_.WaitForExit() }
if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
New-Item $dir -ItemType Directory | Out-Null
Copy-Item '*' $dir -Recurse
Get-ChildItem $dir -Recurse -File | Unblock-File

# Start menu and desktop shortcuts
$shell = New-Object -ComObject WScript.Shell
foreach ($place in 'Programs', 'Desktop') {
    $shortcut = $shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath($place)) 'Skerry.lnk'))
    $shortcut.TargetPath = "$dir\Skerry.exe"
    $shortcut.Save()
}

# Start with Windows
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if ((Read-Host 'Start Skerry with Windows? (y/n)') -eq 'y') {
    Set-ItemProperty $run -Name Skerry -Value "`"$dir\Skerry.exe`""
} else {
    Remove-ItemProperty $run -Name Skerry -ErrorAction SilentlyContinue
}

# List it under Settings > Apps
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Skerry'
New-Item $key -Force | Out-Null
Set-ItemProperty $key -Name DisplayName -Value 'Skerry'
Set-ItemProperty $key -Name DisplayVersion -Value '0.1.0'
Set-ItemProperty $key -Name UninstallString -Value "powershell -NoProfile -ExecutionPolicy Bypass -File `"$dir\uninstall.ps1`""

Start-Process "$dir\Skerry.exe"
Write-Host 'Skerry is installed.'
