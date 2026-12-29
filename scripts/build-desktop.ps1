param([switch]$Test,[string]$Frames="")
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$desktop=Join-Path $root 'desktop'
[Console]::OutputEncoding=[Text.Encoding]::UTF8
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc=Join-Path $fx 'csc.exe'
$kits=Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\UnionMetadata'
$md=Get-ChildItem -Path $kits -Recurse -Filter 'Windows.winmd' | Where-Object {$_.Directory.Name -match '^\d+(\.\d+)+$'} | Sort-Object {[version]$_.Directory.Name} -Descending | Select-Object -First 1
if(!$md){throw '需要 Windows 10 或 11 SDK 的 Windows.winmd'}
$files=@('App.cs','Match.cs','Desktop.cs','Vision.cs','OfflineOcr.cs') | ForEach-Object {Join-Path $desktop "src\$_"}
$database=Join-Path $root 'data.json'
$output=Join-Path $desktop '爆枪答题助手.exe'
$refs=@('/nologo','/optimize+','/platform:x64','/codepage:65001','/r:System.Runtime.dll',
'/r:System.Runtime.WindowsRuntime.dll','/r:System.Runtime.InteropServices.WindowsRuntime.dll',
'/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/r:System.Web.Extensions.dll',
"/r:$($md.FullName)","/resource:$database,bank.json")
if($Test){
    $runner=Join-Path $desktop ("BqtjTests-"+[guid]::NewGuid().ToString("N")+".exe")
    & $csc @refs /define:TEST /main:Bqtj.Checks "/out:$runner" @files (Join-Path $root 'tests/desktop/Checks.cs')
    if($LASTEXITCODE){throw '测试程序编译失败'}
    try{
        $inputFiles=@()
        if($Frames){
            $inputFiles=@(Get-ChildItem -LiteralPath $Frames -File | Where-Object {$_.Name -match '^([abt][0-9.]+[.]raw|t[0-9.]+[.]png)$'} | ForEach-Object {$_.FullName})
            if(!$inputFiles.Count){throw '未找到测试画面'}
        }
        & $runner @inputFiles
        if($LASTEXITCODE){throw '测试失败'}
    }finally{Remove-Item -LiteralPath $runner -ErrorAction SilentlyContinue}
}
& $csc @refs /target:winexe /main:Bqtj.App "/win32icon:$desktop\src\app.ico" "/out:$output" @files
if($LASTEXITCODE){throw '编译失败'}
Get-Item -LiteralPath $output | Select-Object FullName,Length
