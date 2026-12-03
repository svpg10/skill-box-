$ErrorActionPreference = 'Stop'
$app = Join-Path (Split-Path $PSScriptRoot) 'SkillBox.exe'
$setup = Start-Process -FilePath $app -ArgumentList '--install' -WindowStyle Hidden -PassThru -Wait
if ($setup.ExitCode -ne 0) { throw 'Shortcut setup failed. See Setup-status.txt beside the app.' }
Write-Output 'Installed Shift+F9 shortcut and Windows startup shortcut.'
