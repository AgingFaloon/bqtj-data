# 重新生成：题库 CSV / Markdown / 速查页 HTML / data.json（在线自更新用）
# 数据源：爆枪突击_每日问答题库.csv（主库）+ 补充题库_机制题.txt（第七卷，题目|正确答案|干扰项）
# 用法：powershell -NoProfile -ExecutionPolicy Bypass -File bqtj\build.ps1
#       发布时加仓库名（让 HTML 知道去哪拉最新题库）：
#       ... -File bqtj\build.ps1 -Repo 你的用户名/bqtj-data
param(
    [string]$Repo     = 'AgingFaloon/bqtj-data',   # ← 改成你的 GitHub 用户名/仓库名，否则在线自更新不生效
    [string]$GameVer  = 'v37.4',
    [string]$GameDate = '2026-12-08'
)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path
$csvPath  = Join-Path $base '爆枪突击_每日问答题库.csv'
$extraPath = Join-Path $base '补充题库_机制题.txt'
$manualPath = Join-Path $base '手加题库.txt'
$skillPath = Join-Path $base '英雄技能效果.txt'
$mdPath   = Join-Path $base '爆枪突击_每日问答题库.md'
$htmlPath = Join-Path $base '答题速查.html'
$dataPath = Join-Path $base 'data.json'
$indexPath = Join-Path $base 'index.html'

$label = @{ 'life'='第一卷'; 'life2'='第二卷'; 'life3'='第三卷'; 'life4'='第四卷'; 'life5'='第五卷'; 'life6'='第六卷'; 'other'='第七卷（机制补充）' }

# PowerShell 5.1 的 UTF8 带 BOM，7.x 的不带；CSV 必须带 BOM（Excel 直读中文不乱码）
$utf8bom = if ($PSVersionTable.PSVersion.Major -ge 6) { 'utf8BOM' } else { 'UTF8' }

# 1. 读主库
$rows = @()
if (Test-Path $csvPath) {
    foreach ($r in (Import-Csv $csvPath -Encoding UTF8)) {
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
        if ($p.Count -lt 2) { continue }
        $t = $p[0].Trim(); $c = $p[1].Trim(); $w = if ($p.Count -ge 3) { $p[2].Trim() } else { '' }
        if (-not $t -or -not $c) { continue }
        $cn = @($c.Split('/') | Where-Object { $_.Trim() }).Count
        $wn = if ($w) { @($w.Split('/') | Where-Object { $_.Trim() }).Count } else { 0 }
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
        if ($p.Count -lt 2) { continue }
        $t = $p[0].Trim(); $c = $p[1].Trim(); $w = if ($p.Count -ge 3) { $p[2].Trim() } else { '' }
        if (-not $t -or -not $c) { continue }
        $cn = @($c.Split('/') | Where-Object { $_.Trim() }).Count
        $wn = if ($w) { @($w.Split('/') | Where-Object { $_.Trim() }).Count } else { 0 }
        $rows += [pscustomobject]@{ 分卷='other'; 出题人=''; 题目=$t; 正确答案=$c; 其他选项=$w; 正确答案数=$cn; 选项总数=($cn+$wn) }
        $manualCount++
    }
}

# 3. 去重 + 重新编号
$seen = New-Object 'System.Collections.Generic.HashSet[string]'
$uniq = @()
foreach ($r in $rows) { if ($seen.Add($r.题目)) { $uniq += $r } }
$i = 0
foreach ($r in $uniq) { $i++; $r | Add-Member -NotePropertyName 序号 -NotePropertyValue $i -Force }

"主库 $mainCount 题 + 补充 $extraCount 题 + 手加 $manualCount 题 -> 去重后 $($uniq.Count) 题"
$uniq | Group-Object 分卷 | ForEach-Object { "  $($_.Name): $($_.Count)" }

# 4. 写 CSV（UTF-8 带 BOM，Excel 直接读）
$uniq | Select-Object 序号,分卷,出题人,题目,正确答案,其他选项,正确答案数,选项总数 |
    Export-Csv -LiteralPath $csvPath -NoTypeInformation -Encoding $utf8bom

# 5. 写 Markdown
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine("# 爆枪突击 · 每日问答题库（全 $($uniq.Count) 题）")
[void]$sb.AppendLine('')
[void]$sb.AppendLine("> **来源**：《爆枪突击》（原名《爆枪英雄》）客户端问答题数据 ``XMLOut_lifeAskClass``（6 卷）+ ``XMLOut_otherAskClass``（机制补充卷），$GameVer 数据。")
[void]$sb.AppendLine('> **用法**：游戏内「每日问答」每天 5 题；按题目关键词搜索 `Ctrl+F` 即可直接选答案。')
[void]$sb.AppendLine('> **图例**：✅ 正确答案（多选题目会列出全部正确项）｜❌ 干扰项｜✍ 出题人（玩家投稿昵称）。')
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

# 6. 更新速查页 HTML（内嵌 BASE 兜底 + 在线自更新源）并生成 data.json
if (Test-Path $htmlPath) {
    $ver = "$GameVer @ $GameDate"
    $items = $uniq | ForEach-Object {
        $v = $label[$_.分卷]; if (-not $v) { $v = $_.分卷 }
        [pscustomobject]@{ t=[string]$_.题目; c=[string]$_.正确答案; w=[string]$_.其他选项; v=[string]$v; n=[string]$_.序号 }
    }
    # 6a-pre. 英雄技能效果表（给“以下哪个英雄技能不具有X效果”这类题查）：
    #   英雄技能效果.txt 每行：技能名|效果1,效果2（效果来自客户端 XML 的 effectInfoArr）
    $skills = @()
    if (Test-Path $skillPath) {
        foreach ($line in (Get-Content $skillPath -Encoding UTF8)) {
            $line = $line.Trim()
            if (-not $line -or $line.StartsWith('#')) { continue }
            $p = $line.Split('|')
            $n = $p[0].Trim()
            if (-not $n) { continue }
            $eff = @()
            if ($p.Count -ge 2 -and $p[1].Trim()) {
                $eff = @($p[1].Split(',') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
            }
            $skills += [pscustomobject]@{ n = $n; e = @($eff) }
        }
    }
    $skillJson = '[]'
    if ($skills.Count -gt 0) {
        $skillJson = ConvertTo-Json -InputObject @($skills) -Compress -Depth 4
        $skillJson = $skillJson -replace '(?i)\\u003c', '<' -replace '(?i)\\u003e', '>' -replace '(?i)\\u0026', '&'
        $skillJson = $skillJson -replace '</', '<\/'
    }

    # PS 5.1 会把 < > & 转义成 \u003c / \u003e / \u0026，PS 7 不转义。
    # 不统一的话，本地（5.1）和 GitHub Actions（7.x）会互相覆盖同一行，每次提交都产生假差异。
    # 这里统一还原成原字符，再把 </ 转义（防止提前闭合 <script>）。
    $json = ConvertTo-Json -InputObject @($items) -Compress -Depth 4
    $json = $json -replace '(?i)\\u003c', '<' -replace '(?i)\\u003e', '>' -replace '(?i)\\u0026', '&'
    $json = $json -replace '</', '<\/'

    # 6a. data.json —— 在线自更新时拉的就是这个文件
    # 题目内容没变就沿用旧时间戳，否则 Actions 每周都会产生一个只改时间戳的空提交
    # 用 UTC，免得本地（UTC+8）和 GitHub Actions（UTC）的时间戳看起来差 8 小时对不上
    $generated = (Get-Date).ToUniversalTime().ToString('yyyy-MM-dd HH:mm') + ' UTC'
    if (Test-Path $dataPath) {
        try {
            $old = Get-Content $dataPath -Raw -Encoding UTF8 | ConvertFrom-Json
            $oldJson = ConvertTo-Json -InputObject @($old.items) -Compress -Depth 4
            $oldJson = $oldJson -replace '(?i)\\u003c', '<' -replace '(?i)\\u003e', '>' -replace '(?i)\\u0026', '&'
            # 只有「题目完全一致 + 版本一致 + 旧时间戳已是 UTC 格式」才沿用，否则刷新
            if ($oldJson -eq $json -and $old.ver -eq $ver -and ([string]$old.generated) -match 'UTC$') {
                $generated = [string]$old.generated
            }
        } catch { }
    }
    $doc = [pscustomobject]@{ ver = $ver; generated = $generated; count = $uniq.Count; items = $items }
    $jsonDoc = ConvertTo-Json -InputObject $doc -Compress -Depth 6
    $jsonDoc = $jsonDoc -replace '(?i)\\u003c', '<' -replace '(?i)\\u003e', '>' -replace '(?i)\\u0026', '&'
    $jsonDoc = $jsonDoc -replace '</', '<\/'
    [IO.File]::WriteAllText($dataPath, $jsonDoc, (New-Object Text.UTF8Encoding($false)))

    # 6b. 三个在线源（大陆优先 jsDelivr，其次 raw，最后 Pages）
    $parts = $Repo -split '/'
    $owner = $parts[0]
    $name  = if ($parts.Count -ge 2) { $parts[1] } else { '' }
    $remote = @(
        "https://cdn.jsdelivr.net/gh/$Repo@main/data.json"
        "https://raw.githubusercontent.com/$Repo/main/data.json"
        "https://$owner.github.io/$name/data.json"
    ) | ForEach-Object { '"' + $_ + '"' }

    # 用拼接而不是 here-string：题库文本万一含 $ 也不会被 PowerShell 解析
    $block = "/*<<DATA>>*/`n" +
             "const VER = `"$ver`";`n" +
             "const BASE = " + $json + ";`n" +
             "const REMOTE = [" + ($remote -join ', ') + "];`n" +
             "let DATA = BASE;`n" +
             "const SKILLS = " + $skillJson + ";`n" +
             "/*<</DATA>>*/"

    $html = [IO.File]::ReadAllText($htmlPath, [Text.Encoding]::UTF8)
    # 保证 esc 能处理数字/空值（老版本写法在渲染序号时会抛错，导致列表空白）
    $html = $html.Replace("const esc = s => s.replace(", "const esc = s => String(s == null ? '' : s).replace(")
    if ($html -match '/\*<<DATA>>\*/') {
        $rx = [regex]::new('(?s)/\*<<DATA>>\*/.*?/\*<</DATA>>\*/')
        $html = $rx.Replace($html, { param($m) $block })
    } else {
        $rx = [regex]::new('(?s)const DATA = .*?;\s*const q\s*=')
        $html = $rx.Replace($html, { param($m) "$block`nconst q =" })
    }
    [IO.File]::WriteAllText($htmlPath, $html, (New-Object Text.UTF8Encoding($false)))
    "HTML 已更新：$htmlPath"
    "data.json 已生成：$dataPath（$($uniq.Count) 题，$ver）"
    "英雄技能效果表：$($skills.Count) 个技能"

    # 6c. index.html —— 给 GitHub Pages 直接当首页用，省得手动改名
    Copy-Item -LiteralPath $htmlPath -Destination $indexPath -Force
    "index.html 已同步（GitHub Pages 首页）"

    if ($Repo -like 'YOURNAME*') {
        "  ⚠ 未配置 -Repo：在线自更新不会生效（HTML 仍可离线使用）。发布前用 -Repo 你的用户名/仓库名 重新构建。"
    } else {
        $remote | ForEach-Object { "  在线源：" + ($_ -replace '"','') }
    }
}
"完成。"
