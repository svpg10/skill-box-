param([string]$OutputName = 'SkillBox.exe')
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$framework = Split-Path $compiler
$target = Join-Path (Split-Path $PSScriptRoot) $OutputName
$refs = @('System.dll','System.Core.dll','System.Xaml.dll','System.Windows.Forms.dll','System.Drawing.dll','System.Web.Extensions.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$refs += @('WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll') | ForEach-Object { '/reference:' + (Join-Path $framework ('WPF\' + $_)) }
$sources = @('App.cs','Catalog.cs','Collections.cs','PendantArt.cs','PendantWindow.cs','ShelfWindow.cs','DesktopCord.cs','RopePhysics.cs','Repositories.cs','StartupIntegration.cs','Meaning.cs','Orbit.cs','Projection.cs','FolderPrompt.cs','Specs.cs','MotionPreview.cs','PhysicsSpecs.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler /nologo /target:winexe /platform:anycpu /optimize+ "/win32icon:$(Join-Path $PSScriptRoot 'SkillBox.ico')" "/out:$target" @refs @sources
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
Write-Output "Built $target"
$setupTarget = Join-Path (Split-Path $PSScriptRoot) 'Install Skill Box.exe'
& $compiler /nologo /target:winexe /optimize+ "/out:$setupTarget" "/resource:$target,SkillBox.Payload" "/win32icon:$(Join-Path $PSScriptRoot 'SkillBox.ico')" ('/reference:' + (Join-Path $framework 'System.Windows.Forms.dll')) (Join-Path $PSScriptRoot 'Setup.cs')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
