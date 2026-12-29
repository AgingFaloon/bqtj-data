param([switch]$Original)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$dir = $PSScriptRoot
$root = Split-Path -Parent (Split-Path -Parent $dir)
$info = Join-Path $root 'desktop'
$src = if ($Original) { Join-Path $dir '基线\Match.cs' } else { Join-Path $info 'src\Match.cs' }
$app = Join-Path $dir ("test-"+[guid]::NewGuid().ToString("N")+".exe")
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
try {
    & $csc /nologo /optimize+ /platform:x64 /codepage:65001 /r:System.Web.Extensions.dll "/resource:$root\data.json,bank.json" "/out:$app" $src "$dir\匹配测试.cs"
    if ($LASTEXITCODE) { throw '编译失败' }
    & $app
    if ($LASTEXITCODE) { throw '匹配测试存在未通过的项目，请查看上方输出。' }
} finally {
    if (Test-Path -LiteralPath $app) { Remove-Item -LiteralPath $app }
}
