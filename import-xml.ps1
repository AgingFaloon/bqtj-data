#   xml/250_XMLOut_lifeAskClass.bin   -> 爆枪突击_每日问答题库.csv   的主库部分（六卷 541 题）
#   xml/91_XMLOut_otherAskClass.bin   -> 补充题库_机制题.txt          （第七卷机制题 76 题）
#
# 用法：
#   # 1) 离线校验：用本地存档解析，逐条比对现有文件，只报告不写
#   pwsh -File bqtj\import-xml.ps1 -Local -Verify
#   # 2) 离线重建：解析本地 XML → 写 CSV / txt
#   pwsh -File bqtj\import-xml.ps1 -Local
#   # 3) 联网：拉最新 .bin → 写源文件 → 顺手跑 build.ps1
#   pwsh -File bqtj\import-xml.ps1 -Rebuild -Repo 用户名/bqtj-data
#   # 4) 只处理其中一份
#   pwsh -File bqtj\import-xml.ps1 -Local -Only other -Verify
param(
    [ValidateSet('both','main','other')]
    [string]$Only = 'both',
    [switch]$Local,                       # 不联网，用目录里现成的 原始数据_*.xml
    [switch]$Verify,                      # 只比对，不写文件
    [switch]$Rebuild,                     # 写完调用 build.ps1
    [string]$Repo     = '',
    [string]$GameVer  = 'v37.4',
    [string]$GameDate = '2026-12-08'
)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$csvPath   = Join-Path $base '爆枪突击_每日问答题库.csv'
$txtPath   = Join-Path $base '补充题库_机制题.txt'

$RepoData = 'zzl-Jiang/bqtj-wiki-tools'
function Get-Sources([string]$rel) {
    # 顺序：jsDelivr→ ghproxy 镜像 → raw
    @(
        "https://cdn.jsdelivr.net/gh/$RepoData@main/xml/$rel"
        "https://ghproxy.net/https://raw.githubusercontent.com/$RepoData/main/xml/$rel"
        "https://raw.githubusercontent.com/$RepoData/main/xml/$rel"
    )
}

function Get-AskXml {
    param([string[]]$Urls, [string]$LocalGlob, [string]$CachePath)
    if ($Local) {
        $f = Get-ChildItem $base -Filter $LocalGlob | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if (-not $f) { throw "本地找不到 $LocalGlob" }
        "解析本地：$($f.Name)（$([math]::Round($f.Length/1024,1)) KB）"
        return [IO.File]::ReadAllText($f.FullName, [Text.Encoding]::UTF8)
    }
    foreach ($u in $Urls) {
        try {
            Write-Host "下载：$u"
            $r = Invoke-WebRequest -Uri $u -UseBasicParsing -TimeoutSec 60
            $text = if ($r.Content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($r.Content) } else { [string]$r.Content }
            [IO.File]::WriteAllText($CachePath, $text, (New-Object Text.UTF8Encoding($false)))
            Write-Host "已缓存：$(Split-Path $CachePath -Leaf)（$([math]::Round($text.Length/1024,1)) KB）"
            return $text
        } catch {
            Write-Host "  失败：$($_.Exception.Message)"
        }
    }
    throw "所有源都失败：$($Urls[0])"
}

function Convert-AskXml {
    # 按文档顺序扫 <father name="…"> 与 <ask …>…</ask>，因此 CDATA 段里那些无 author 的题也能正确归卷
    param([string]$Text)
    $rx = [regex]'(?s)<father\s+name="([^"]+)"|<ask\b([^>]*)>(.*?)</ask>'
    $recs = New-Object System.Collections.Generic.List[object]
    $cur = ''
    $skipped = 0
    foreach ($m in $rx.Matches($Text)) {
        if ($m.Groups[1].Success) { $cur = $m.Groups[1].Value.Trim(); continue }
        $attrs = $m.Groups[2].Value
        $body  = $m.Groups[3].Value

        $author = ''
        $am = [regex]::Match($attrs, 'author="([^"]*)"')
        #不Trim的原因是部分作者名带首尾空格（如 "『小可爱』沧海 "），要与历史 CSV 保持一致
        if ($am.Success) { $author = $am.Groups[1].Value }

        $tm = [regex]::Match($body, '(?s)<title>(.*?)</title>')
        $title = if ($tm.Success) { $tm.Groups[1].Value.Trim() } else { '' }

        $corrects = @([regex]::Matches($body, '(?s)<correct>(.*?)</correct>') |
                      ForEach-Object { $_.Groups[1].Value.Trim() } | Where-Object { $_ })
        $errors = @([regex]::Matches($body, '(?s)<error>(.*?)</error>') |
                    ForEach-Object { $_.Groups[1].Value.Trim() } | Where-Object { $_ })

        if (-not $title -or $corrects.Count -eq 0) { $skipped++; continue }

        $recs.Add([pscustomobject]@{
            分卷       = $cur
            出题人     = $author
            题目       = $title
            正确答案   = ($corrects -join ' / ')
            其他选项   = ($errors -join ' / ')
            正确答案数 = $corrects.Count
            选项总数   = ($corrects.Count + $errors.Count)
        })
    }
    Write-Host "解析出 $($recs.Count) 题（跳过 $skipped 条残缺）"
    $recs | Group-Object 分卷 | ForEach-Object { Write-Host "  $($_.Name): $($_.Count)" }
    ,$recs
}

$doMain  = $Only -in 'both','main'
$doOther = $Only -in 'both','other'
$fail = 0

# ---------- 主库：六卷 ----------
if ($doMain) {
    "---- 主库 lifeAskClass ----"
    $text = Get-AskXml -Urls (Get-Sources '250_XMLOut_lifeAskClass.bin') `
                       -LocalGlob '原始数据_lifeAskClass_*.xml' `
                       -CachePath (Join-Path $base '原始数据_lifeAskClass_最新.xml')
    $recs = Convert-AskXml $text

    if ($Verify) {
        $old = @(Import-Csv $csvPath -Encoding UTF8 | Where-Object { $_.分卷 -like 'life*' })
        "现有 CSV 主库：$($old.Count) 题"
        $bad = @()
        $n = [Math]::Min($old.Count, $recs.Count)
        for ($i = 0; $i -lt $n; $i++) {
            $o = $old[$i]; $r = $recs[$i]
            foreach ($f in '分卷','出题人','题目','正确答案','其他选项','正确答案数','选项总数') {
                if ([string]$o.$f -ne [string]$r.$f) { $bad += "第 $($i+1) 条 [$f] CSV='$($o.$f)' / XML='$($r.$f)'" }
            }
        }
        if ($bad.Count -eq 0 -and $old.Count -eq $recs.Count) { "校验：完全一致（$($recs.Count) 题逐字段相同）" }
        else { "校验：$($bad.Count) 处不一致（CSV $($old.Count) / XML $($recs.Count)）"; $bad | Select-Object -First 8 | ForEach-Object { "    $_" }; $fail++ }
    } else {
        $utf8bom = if ($PSVersionTable.PSVersion.Major -ge 6) { 'utf8BOM' } else { 'UTF8' }
        $recs | Export-Csv -LiteralPath $csvPath -NoTypeInformation -Encoding $utf8bom
        "已写入 CSV 主库：$(Split-Path $csvPath -Leaf)（$($recs.Count) 题）"
    }
}

# ---------- 第七卷：机制题 ----------
if ($doOther) {
    "---- 第七卷 otherAskClass ----"
    $text = Get-AskXml -Urls (Get-Sources '91_XMLOut_otherAskClass.bin') `
                       -LocalGlob '原始数据_otherAskClass_*.xml' `
                       -CachePath (Join-Path $base '原始数据_otherAskClass_最新.xml')
    $recs = Convert-AskXml $text
    $lines = @($recs | ForEach-Object { $_.题目 + '|' + $_.正确答案 + '|' + $_.其他选项 })

    if ($Verify) {
        $old = @(Get-Content $txtPath -Encoding UTF8 | Where-Object { $_.Trim() })
        "现有 TXT：$($old.Count) 行"
        $bad = @()
        $n = [Math]::Min($old.Count, $lines.Count)
        for ($i = 0; $i -lt $n; $i++) {
            if ($old[$i].Trim() -ne $lines[$i].Trim()) { $bad += "第 $($i+1) 行`n      TXT: $($old[$i])`n      XML: $($lines[$i])" }
        }
        if ($bad.Count -eq 0 -and $old.Count -eq $lines.Count) { "校验：完全一致（$($lines.Count) 行逐字相同）" }
        else { "校验：$($bad.Count) 行不一致（TXT $($old.Count) / XML $($lines.Count)）"; $bad | Select-Object -First 5 | ForEach-Object { "    $_" }; $fail++ }
        "多答案题（正确答案≥2）：$(($recs | Where-Object { $_.正确答案数 -ge 2 }).Count) 道"
    } else {
        $out = ($lines -join "`n") + "`n"
        [IO.File]::WriteAllText($txtPath, $out, (New-Object Text.UTF8Encoding($false)))
        "已写入 TXT：$(Split-Path $txtPath -Leaf)（$($lines.Count) 行）"
    }
}

if ($Verify -and $fail -gt 0) { "结果：有 $fail 处校验失败"; exit 1 }

# ---------- 可选：接着重建全部产物 ----------
if ($Rebuild -and -not $Verify) {
    # Linux/PS7 上没有 powershell.exe，只有 pwsh
    $hostExe = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }

    # 顺带刷新英雄技能效果表（失败不阻塞：保留旧表也照样能重建题库）
    $skillScript = Join-Path $base 'import-skills.ps1'
    if (Test-Path $skillScript) {
        "---- 同步英雄技能效果表 ----"
        & $hostExe -NoProfile -ExecutionPolicy Bypass -File $skillScript
        if ($LASTEXITCODE -ne 0) { "警告：英雄技能效果表同步失败（exit $LASTEXITCODE），保留旧表继续重建" }
    }

    $bargs = @('-NoProfile','-ExecutionPolicy','Bypass','-File', (Join-Path $base 'build.ps1'),
               '-GameVer', $GameVer, '-GameDate', $GameDate)
    if ($Repo) { $bargs += @('-Repo', $Repo) }
    & $hostExe @bargs
}
