#requires -Version 7.0
# 重新生成：题库 CSV / Markdown / 速查页 HTML / data.json（在线自更新用）
# 数据源：爆枪突击_每日问答题库.csv（主库）+ 补充题库_机制题.txt（第七卷，题目|正确答案|干扰项）

param(
    [string]$Repo     = 'AgingFaloon/bqtj-data',
    [string]$GameVer  = '',
    [string]$GameDate = ''
)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$config = Get-Content (Join-Path $base 'version.json') -Raw -Encoding UTF8 | ConvertFrom-Json
if (-not $GameVer) { $GameVer = $config.gameVer }
if (-not $GameDate) { $GameDate = $config.gameDate }
if ($GameVer -notmatch '^v[0-9]+(\.[0-9]+)*$' -or $GameDate -notmatch '^\d{4}-\d{2}-\d{2}$') { throw '请检查 version.json 的版本和日期' }
if ($Repo -notmatch '^[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+$') { throw 'Repo 应为 用户名/仓库名' }
$csvPath  = Join-Path $base '爆枪突击_每日问答题库.csv'
$extraPath = Join-Path $base '补充题库_机制题.txt'
$manualPath = Join-Path $base '手加题库.txt'
$skillPath = Join-Path $base '技能与奖励.json'
$manualTitles = [Collections.Generic.HashSet[string]]::new()
$mdPath   = Join-Path $base '爆枪突击_每日问答题库.md'
$htmlPath = Join-Path $base '答题速查.html'
$dataPath = Join-Path $base 'data.json'
$indexPath = Join-Path $base 'index.html'

$label = @{ 'life'='第一卷'; 'life2'='第二卷'; 'life3'='第三卷'; 'life4'='第四卷'; 'life5'='第五卷'; 'life6'='第六卷'; 'other'='第七卷（机制补充）' }

$utf8bom = if ($PSVersionTable.PSVersion.Major -ge 6) { 'utf8BOM' } else { 'UTF8' }

# 1. 读主库
$rows = @()
if (Test-Path $csvPath) {
    foreach ($r in (Import-Csv $csvPath -Encoding UTF8)) {
        # 第七卷始终从两个 TXT 重建，防止旧 CSV 遮住修订。
        if ($r.分卷 -eq 'other') { continue }
        $rows += [pscustomobject]@{ 分卷=$r.分卷; 出题人=$r.出题人; 题目=$r.题目; 正确答案=$r.正确答案; 其他选项=$r.其他选项; 正确答案数=[int]$r.正确答案数; 选项总数=[int]$r.选项总数 }
    }
}
$mainCount = $rows.Count

# 2. 读补充库
$extraCount = 0
if (Test-Path $extraPath) {
    foreach ($line in (Get-Content $extraPath -Encoding UTF8)) {
        if (-not $line.Trim()) { continue }
        $p = $line.Split('|')
        if ($p.Count -lt 2 -or $p.Count -gt 3) { throw "请检查题库行 $line" }
        $t = $p[0].Trim(); $c = $p[1].Trim(); $w = if ($p.Count -ge 3) { $p[2].Trim() } else { '' }
        if (-not $t -or -not $c) { throw "题干或答案缺失 $line" }
        $cn = @($c.Split(' / ') | Where-Object { $_.Trim() }).Count
        $wn = if ($w) { @($w.Split(' / ') | Where-Object { $_.Trim() }).Count } else { 0 }
        $rows += [pscustomobject]@{ 分卷='other'; 出题人=''; 题目=$t; 正确答案=$c; 其他选项=$w; 正确答案数=$cn; 选项总数=($cn+$wn) }
        $extraCount++
    }
}

# 2b. 读手加库（不会被 import-xml.ps1 覆盖，放人工从游戏里补的题）
$manualCount = 0
if (Test-Path $manualPath) {
    foreach ($line in (Get-Content $manualPath -Encoding UTF8)) {
        $line = $line.Trim()
        if (-not $line -or $line.StartsWith('#')) { continue }
        $p = $line.Split('|')
        if ($p.Count -lt 2 -or $p.Count -gt 3) { throw "请检查题库行 $line" }
        $t = $p[0].Trim(); $c = $p[1].Trim(); $w = if ($p.Count -ge 3) { $p[2].Trim() } else { '' }
        if (-not $t -or -not $c) { throw "题干或答案缺失 $line" }
        $cn = @($c.Split(' / ') | Where-Object { $_.Trim() }).Count
        $wn = if ($w) { @($w.Split(' / ') | Where-Object { $_.Trim() }).Count } else { 0 }
        $rows += [pscustomobject]@{ 分卷='other'; 出题人=''; 题目=$t; 正确答案=$c; 其他选项=$w; 正确答案数=$cn; 选项总数=($cn+$wn) }
        [void]$manualTitles.Add($t)
        $manualCount++
    }
}

# 3. 去重 + 重新编号
$seen = [Collections.Generic.Dictionary[string,object]]::new()
$uniq = @()
foreach ($r in $rows) {
    if (-not $r.题目.Trim() -or -not $r.正确答案.Trim()) { throw '题干或答案为空' }
    if ($seen.ContainsKey($r.题目)) {
        $prior=$seen[$r.题目]
        if ($prior.正确答案 -cne $r.正确答案 -or $prior.其他选项 -cne $r.其他选项) { throw "同题干选项或答案冲突 $($r.题目)" }
        [void]$manualTitles.Remove($r.题目)
        continue
    }
    $seen[$r.题目]=$r
    $uniq+=$r
}
$i = 0
foreach ($r in $uniq) { $i++; $r | Add-Member -NotePropertyName 序号 -NotePropertyValue $i -Force }

"主库 $mainCount 题 + 补充 $extraCount 题 + 手加 $manualCount 题 -> 去重后 $($uniq.Count) 题"
$uniq | Group-Object 分卷 | ForEach-Object { "  $($_.Name): $($_.Count)" }

if (-not $mainCount -or -not $extraCount -or -not (Test-Path $skillPath)) { throw '源文件不完整，停止生成' }
if (Test-Path $dataPath) {
    $before = Get-Content $dataPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($uniq.Count -lt $before.items.Count) { throw '题目数量减少，停止构建，请检查上游数据' }
}

function Json-Line($value) {
    (ConvertTo-Json -InputObject $value -Compress -Depth 12).Replace('<','\u003c').Replace('>','\u003e').Replace('&','\u0026')
}
$aux=Get-Content -LiteralPath $skillPath -Encoding utf8 -Raw | ConvertFrom-Json
$skills=@($aux.skills)
$rewards=@($aux.rewards)
if ($skills.Count -lt 65 -or $skills.Count -lt @($before.skills).Count -or $rewards.Count -ne 2 -or
    @($skills | Where-Object {$_.desc}).Count -lt 64 -or
    @($skills.n | Select-Object -Unique).Count -ne $skills.Count) { throw '技能或奖励数据不完整' }
$notes=Get-Content -LiteralPath (Join-Path $base '题目解析.json') -Encoding utf8 -Raw | ConvertFrom-Json
$items=@(foreach ($r in $uniq) {
    $v=$label[$r.分卷]
    if (!$v) { $v=$r.分卷 }
    $item=[ordered]@{t=$r.题目;c=$r.正确答案;w=[string]$r.其他选项;v=$v;n=[string]$r.序号}
    if ($manualTitles.Contains($r.题目)) { $item.manual=$true }
    foreach ($note in $notes) {
        if ($note.t -ceq $r.题目 -and $note.c -ceq $r.正确答案) { $item.why=$note.why }
    }
    $item
})
$ver="$GameVer @ $GameDate"
$generated=[DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss')+' UTC'
$old=@{}
foreach($d in $before.items){$old[$d.t]=$d}
foreach($d in $items){
    if(!$old[$d.t]) { Write-Host "新增 $($d.t)" }
    elseif($old[$d.t].c -cne $d.c -or $old[$d.t].w -cne $d.w) { Write-Host "选项变化 $($d.t) [$($old[$d.t].c)] → [$($d.c)]" }
}
foreach($d in $before.items){if(!$seen.ContainsKey($d.t)){Write-Host "已删除 $($d.t)"}}
$json=Json-Line $items
$skillJson=Json-Line $skills
$giftJson=Json-Line $rewards
if ($before.schema -eq 2 -and $before.ver -ceq $ver -and (Json-Line $before.items) -ceq $json -and
    (Json-Line $before.skills) -ceq $skillJson -and (Json-Line $before.rewards) -ceq $giftJson) {
    $generated=$before.generated
}
$doc=[ordered]@{schema=2;ver=$ver;generated=$generated;count=$items.Count;items=$items;skills=$skills;rewards=$rewards}
$parts=$Repo.Split('/')
$remote=@("https://cdn.jsdelivr.net/gh/$Repo@main/data.json","https://raw.githubusercontent.com/$Repo/main/data.json","https://$($parts[0]).github.io/$($parts[1])/data.json")
$block=@('/*<<DATA>>*/',('const VER = '+(Json-Line $ver)+';'),('const BASE = '+$json+';'),
    ('const REMOTE = '+(Json-Line $remote)+';'),('const GENERATED = '+(Json-Line $generated)+';'),
    ('const SKILLS = '+$skillJson+';'),('const REWARDS = '+$giftJson+';'),'/*<</DATA>>*/') -join [char]10
$html=[IO.File]::ReadAllText($htmlPath)
$rx=[regex]::new('(?s)/\*<<DATA>>\*/.*?/\*<</DATA>>\*/')
if ($rx.Matches($html).Count -ne 1) {throw '找不到唯一数据区'}
$html=$rx.Replace($html,{param($m) $block})
# 4. 写 CSV（UTF-8 带 BOM，Excel 直接读）
$uniq | Select-Object 序号,分卷,出题人,题目,正确答案,其他选项,正确答案数,选项总数 |
    Export-Csv -LiteralPath $csvPath -NoTypeInformation -Encoding $utf8bom

# 5. 写 Markdown
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine("# 爆枪突击 · 每日问答题库（全 $($uniq.Count) 题）")
[void]$sb.AppendLine('')
[void]$sb.AppendLine("> **来源**：《爆枪突击》（原名《爆枪英雄》）客户端问答题数据 ``XMLOut_lifeAskClass``（6 卷）+ ``XMLOut_otherAskClass``（机制补充卷）和手加题库，$GameVer 数据。")
[void]$sb.AppendLine('> **用法**：游戏内「每日问答」每天 5 题；按题目关键词搜索 `Ctrl+F` 即可直接选答案。')
[void]$sb.AppendLine('> **图例**：✅ 正确答案（列出题库内所有可用答案，按画面选项作答）｜❌ 干扰项｜✍ 出题人（玩家投稿昵称）。')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('## 目录')
foreach ($g in ($uniq | Group-Object 分卷)) { $nm = $label[$g.Name]; if (-not $nm) { $nm = $g.Name }; [void]$sb.AppendLine("- **$nm**（$($g.Name)）· $($g.Count) 题") }
[void]$sb.AppendLine('')
foreach ($g in ($uniq | Group-Object 分卷)) {
    $nm = $label[$g.Name]; if (-not $nm) { $nm = $g.Name }
    [void]$sb.AppendLine("## $nm（$($g.Name)）· $($g.Count) 题")
    [void]$sb.AppendLine('')
    $n = 0
    foreach ($r in $g.Group) {
        $n++
        [void]$sb.AppendLine("**$n. $($r.题目)**")
        [void]$sb.AppendLine('')
        [void]$sb.AppendLine("- ✅ 正确答案：$($r.正确答案)")
        if ($r.其他选项) { [void]$sb.AppendLine("- ❌ 干扰项：$($r.其他选项)") }
        if ($r.出题人)   { [void]$sb.AppendLine("- ✍ 出题人：$($r.出题人)") }
        [void]$sb.AppendLine('')
    }
}
[IO.File]::WriteAllText($mdPath, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))


[IO.File]::WriteAllText($dataPath,(Json-Line $doc))
[IO.File]::WriteAllText($htmlPath,$html)
[IO.File]::WriteAllText($indexPath,$html)
Write-Host "Plus 1.2 已生成 $ver · $($items.Count) 题 · $($skills.Count) 技能 · 更新源 $Repo"
