$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
& (Join-Path $root 'build.ps1')
$exe = Join-Path $root '双柴桌面宠物.exe'
$test = Start-Process -FilePath $exe -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if ($test.ExitCode -ne 0) { throw 'Runtime self-test failed' }
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$stage = Join-Path $dist ('MaojianFubao-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage | Out-Null
foreach ($name in @('双柴桌面宠物.exe','使用说明.html','README.md','identity-brief.md','shibas.ico')) {
    Copy-Item -LiteralPath (Join-Path $root $name) -Destination $stage
}
Copy-Item -LiteralPath (Join-Path $root 'assets') -Destination $stage -Recurse
Copy-Item -LiteralPath (Join-Path $root 'qa') -Destination $stage -Recurse
$zip = Join-Path $dist 'MaojianFubao-Windows-x64.zip'
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $dist 'SHA256SUMS.txt'), ($hash + '  MaojianFubao-Windows-x64.zip' + [Environment]::NewLine), (New-Object Text.UTF8Encoding($false)))
Write-Output $zip
