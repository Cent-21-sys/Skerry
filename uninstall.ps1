Get-Process Skerry -ErrorAction SilentlyContinue | ForEach-Object { $_.Kill(); $_.WaitForExit() }
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'Skerry.lnk') -ErrorAction SilentlyContinue
Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) 'Skerry.lnk') -ErrorAction SilentlyContinue
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name Skerry -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Skerry' -ErrorAction SilentlyContinue
Set-Location $env:TEMP
Remove-Item $PSScriptRoot -Recurse -Force
