$ErrorActionPreference = 'Stop'
$taskRoot = $PSScriptRoot
$framework = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs = @('System.dll','System.Core.dll','System.Drawing.dll','System.Windows.Forms.dll','System.Web.Extensions.dll','System.Xaml.dll') | ForEach-Object { Join-Path $framework $_ }
$refs += @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll') | ForEach-Object { Join-Path (Join-Path $framework 'WPF') $_ }
$compileArgs = @('/nologo','/target:winexe','/platform:x64','/optimize+',('/out:' + (Join-Path $taskRoot '双柴桌面宠物.exe')))
$compileArgs += $refs | ForEach-Object { '/reference:' + $_ }
if (Test-Path -LiteralPath (Join-Path $taskRoot 'shibas.ico')) { $compileArgs += '/win32icon:' + (Join-Path $taskRoot 'shibas.ico') }
$compileArgs += Join-Path $taskRoot 'DesktopShibas.cs'
& (Join-Path $framework 'csc.exe') @compileArgs
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed' }
