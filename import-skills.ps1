# 从上游客户端 XML 重新生成 英雄技能效果.txt（“以下哪个英雄技能不具有X效果”这类题用）
# 数据源：76_XMLOut_heroClass.bin（英雄可学技能名单 studyCnNameArr / p1SkillArr）
#         + 18 个含 <effectInfoArr> 的技能表 XML（<skill> 块里的 cnName / effectInfoArr）
# 用法：
#   pwsh -File bqtj\import-skills.ps1                           # 联网拉最新 → 写 英雄技能效果.txt
#   pwsh -File bqtj\import-skills.ps1 -XmlDir <本地XML目录> -Verify  # 用本地 XML 只校验不写
#   （import-xml.ps1 -Rebuild 会自动调用本脚本，无需单独跑）
param(
    [string]$XmlDir = '',    # 指定本地 XML 目录（不联网）；留空则从上游下载
    [switch]$Verify          # 只比对 英雄技能效果.txt，不写文件
)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$outPath = Join-Path $base '英雄技能效果.txt'
$RepoData = 'zzl-Jiang/bqtj-wiki-tools'
$heroFile = '76_XMLOut_heroClass.bin'

# 含 <effectInfoArr> 的技能表（2026-12 全仓扫描结果）；顺序 = 取定义的优先级，靠前的优先
$skillFiles = @(
    '286_XMLOut_heroSkillClass.bin', '184_XMLOut_wenJieSkillClass.bin', '327_XMLOut_yingSkillClass.bin',
    '398_XMLOut_xinLingSkillClass.bin', '126_XMLOut_doctorSkillClass.bin', '154_XMLOut_partsSkillClass.bin',
    '209_XMLOut_vehicleSkillClass.bin', '157_XMLOut_deathRoleSkillClass.bin', '112_XMLOut_peakSkillClass.bin',
    '124_XMLOut__00_DesertTankClass.bin', '136_XMLOut__33_PunisherClass.bin', '12_XMLOut__31_BlueWhaleClass.bin',
    '22_XMLOut__11_DiggersClass.bin', '236_XMLOut__01_DaybreakClass.bin', '238_XMLOut__12_RedMotoClass.bin',
    '317_XMLOut__02_RedReaperClass.bin', '31_XMLOut__03_ProphetClass.bin', '386_XMLOut__04_TitansClass.bin'
)
$priority = @(
    '286_XMLOut_heroSkillClass.bin', '184_XMLOut_wenJieSkillClass.bin', '327_XMLOut_yingSkillClass.bin',
    '398_XMLOut_xinLingSkillClass.bin', '126_XMLOut_doctorSkillClass.bin', '154_XMLOut_partsSkillClass.bin',
    '209_XMLOut_vehicleSkillClass.bin', '157_XMLOut_deathRoleSkillClass.bin', '112_XMLOut_peakSkillClass.bin'
)

function Get-XmlText([string]$name) {
    if ($XmlDir) {
        $p = Join-Path $XmlDir $name
        if (-not (Test-Path $p)) { throw "本地找不到 $name（$XmlDir）" }
        return [IO.File]::ReadAllText($p, [Text.Encoding]::UTF8)
    }
    $urls = @(
        "https://cdn.jsdelivr.net/gh/$RepoData@main/xml/$name"
        "https://ghproxy.net/https://raw.githubusercontent.com/$RepoData/main/xml/$name"
        "https://raw.githubusercontent.com/$RepoData/main/xml/$name"
    )
    foreach ($u in $urls) {
        try {
            $r = Invoke-WebRequest -Uri $u -UseBasicParsing -TimeoutSec 60
            $text = if ($r.Content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($r.Content) } else { [string]$r.Content }
            return $text
        } catch { Write-Host "  $name 下载失败：$($_.Exception.Message)" }
    }
    throw "所有源都失败：$name"
}

# 1. 英雄可学技能名单
$heroText = Get-XmlText $heroFile
$nameSet = New-Object 'System.Collections.Generic.HashSet[string]'
foreach ($tag in 'studyCnNameArr', 'p1SkillArr') {
    $rx = [regex]("(?s)<$tag>(.*?)</$tag>")
    foreach ($m in $rx.Matches($heroText)) {
        foreach ($x in ($m.Groups[1].Value -split '[,，]')) {
            $n = $x.Trim()
            if ($n) { [void]$nameSet.Add($n) }
        }
    }
}
if ($nameSet.Count -eq 0) { throw "没解析出英雄技能名单（$heroFile 结构变了吗？）" }

# 2. 各技能表里的 cnName → effectInfoArr
$defs = @{}
$rxSkill = [regex]'(?s)<skill\b[^>]*>(.*?)</skill>'
foreach ($f in $skillFiles) {
    $t = Get-XmlText $f
    foreach ($m in $rxSkill.Matches($t)) {
        $b = $m.Groups[1].Value
        $cm = [regex]::Match($b, '(?s)<cnName>(.*?)</cnName>')
        if (-not $cm.Success) { continue }
        $cn = $cm.Groups[1].Value.Trim()
        if (-not $cn) { continue }
        $em = [regex]::Match($b, '(?s)<effectInfoArr>(.*?)</effectInfoArr>')
        $eff = if ($em.Success) { $em.Groups[1].Value.Trim() } else { '' }
        if (-not $defs.ContainsKey($cn)) { $defs[$cn] = New-Object System.Collections.ArrayList }
        [void]$defs[$cn].Add([pscustomobject]@{ f = $f; e = $eff })
    }
}

function Get-Effect([string]$n) {
    if (-not $defs.ContainsKey($n)) { return '' }
    $list = $defs[$n]
    foreach ($pf in $priority) {
        foreach ($d in $list) { if ($d.f -eq $pf -and $d.e) { return $d.e } }
    }
    foreach ($d in $list) { if ($d.e) { return $d.e } }
    return ''
}

# 3. 输出（按 Unicode 码点排序，与历史文件保持同一顺序）
$arr = [string[]]@($nameSet)
[Array]::Sort($arr, [System.StringComparer]::Ordinal)
$rows = @()
foreach ($n in $arr) { $rows += [pscustomobject]@{ n = $n; e = (Get-Effect $n) } }

$sb = New-Object System.Text.StringBuilder
[void]$sb.Append("# 英雄技能效果表（来源：爆枪突击客户端 XML；技能=可学习英雄技能，效果=effectInfoArr）`n")
[void]$sb.Append("# 格式：技能名|效果1,效果2（无效果标签的写作 技能名| ）`n")
foreach ($r in $rows) { [void]$sb.Append("$($r.n)|$($r.e)`n") }
$text = $sb.ToString()

if ($Verify) {
    if (-not (Test-Path $outPath)) { "校验：找不到 $outPath"; exit 1 }
    $cur = @{}
    foreach ($line in (Get-Content $outPath -Encoding UTF8)) {
        $line = $line.Trim()
        if (-not $line -or $line.StartsWith('#')) { continue }
        $p = $line.Split('|')
        if ($p.Count -ge 2 -and $p[0].Trim()) { $cur[$p[0].Trim()] = $p[1].Trim() }
    }
    $bad = 0
    foreach ($r in $rows) {
        if (-not $cur.ContainsKey($r.n)) { "  缺少：$($r.n)"; $bad++ }
        elseif ([string]$cur[$r.n] -ne [string]$r.e) { "  不一致：$($r.n) 现有='$($cur[$r.n])' / XML='$($r.e)'"; $bad++ }
    }
    if ($cur.Count -ne $rows.Count) { "  条数不一致：现有 $($cur.Count) / XML $($rows.Count)"; $bad++ }
    if ($bad -eq 0) { "校验：完全一致（$($rows.Count) 个英雄技能）" } else { "校验：$bad 处不一致"; exit 1 }
    exit 0
}

[IO.File]::WriteAllText($outPath, $text, (New-Object Text.UTF8Encoding($false)))
$withEff = @($rows | Where-Object { $_.e }).Count
"英雄技能效果表已写入：$(Split-Path $outPath -Leaf)（$($rows.Count) 个技能，其中 $withEff 个有效果标签）"
