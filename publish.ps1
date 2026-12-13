# 一键发布：把仓库名写死进 HTML → 重建全部产物 → 生成 Pages / Actions 需要的文件 → 打印上传清单
#
# 用法：
#   powershell -NoProfile -ExecutionPolicy Bypass -File bqtj\publish.ps1 -Repo 你的用户名/bqtj-data
#   可选：-GameVer v38.1 -GameDate 2026-12-20   （版本标注会写进页面顶部）
param(
    [string]$Repo     = 'YOURNAME/bqtj-data',
    [string]$GameVer  = 'v37.4',
    [string]$GameDate = '2026-12-08'
)
$ErrorActionPreference = 'Stop'
$base = Split-Path -Parent $MyInvocation.MyCommand.Path

# 1. 重建（把 -Repo 写进 HTML 的 REMOTE，并生成 data.json / index.html）
$bargs = @('-NoProfile','-ExecutionPolicy','Bypass','-File', (Join-Path $base 'build.ps1'),
           '-Repo', $Repo, '-GameVer', $GameVer, '-GameDate', $GameDate)
& powershell @bargs

# 2. GitHub Pages 用：关掉 Jekyll，免得处理中文文件名
$nojekyll = Join-Path $base '.nojekyll'
if (-not (Test-Path $nojekyll)) { [IO.File]::WriteAllText($nojekyll, '', (New-Object Text.UTF8Encoding($false))) }

# 3. GitHub Actions：每周自动拉最新客户端 XML 并重建
$wfDir = Join-Path $base '.github\workflows'
$null = New-Item -ItemType Directory -Force -Path $wfDir
$wf = @'
name: 题库自动同步

on:
  schedule:
    - cron: "17 3 * * 1"   # 每周一 03:17 UTC = 北京时间 11:17
  workflow_dispatch: {}

permissions:
  contents: write

jobs:
  sync:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: 拉最新客户端 XML 并重建
        shell: pwsh
        run: ./import-xml.ps1 -Rebuild -Repo "${{ github.repository }}" -GameVer "__VER__" -GameDate "__DATE__"

      - name: 有变化就提交
        run: |
          if [ -n "$(git status --porcelain)" ]; then
            git config user.name  "bqtj-bot"
            git config user.email "bqtj-bot@users.noreply.github.com"
            git add -A
            git commit -m "chore: 自动同步题库 $(date -u +%F)"
            git push
          else
            echo "题库无变化，跳过提交"
          fi

      - name: 让 jsDelivr 缓存失效
        run: curl -s "https://purge.jsdelivr.net/gh/${{ github.repository }}@main/data.json" || true
'@
$wf = $wf.Replace('__VER__', $GameVer).Replace('__DATE__', $GameDate)
[IO.File]::WriteAllText((Join-Path $wfDir 'update.yml'), $wf, (New-Object Text.UTF8Encoding($false)))

# 4. 仓库 README（给访问者看的）
$readme = @'
# 爆枪突击 · 每日问答速查

《爆枪突击》（原名《爆枪英雄》）客户端问答题库，共 617 题：

- **第一卷~第六卷**：`XMLOut_lifeAskClass`（每日问答）
- **第七卷**：`XMLOut_otherAskClass`（机制题）

数据由游戏客户端 XML 导出，每道题含**题干、正确答案、干扰项、分卷**，多选题会标出全部正确项。

## 在线打开

https://__OWNER__.github.io/__NAME__/

输入题目里的任意几个字即可（如「保级」「北极熊」）。页面内嵌了一份完整题库，**断网也能用**；联网时会在启动后静默拉取 `data.json`，自动变成最新版本。

## 文件

| 文件 | 说明 |
|---|---|
| `index.html` | 速查页（GitHub Pages 首页） |
| `data.json` | 题库数据，`{ver, generated, count, items}` |
| `爆枪突击_每日问答题库.csv` | 完整表（UTF-8 带 BOM，Excel 可直开） |
| `爆枪突击_每日问答题库.md` | 分卷可读版 |
| `import-xml.ps1` | 从客户端 XML 重新生成主库 CSV |
| `build.ps1` | 重建 CSV / MD / data.json / HTML |
| `publish.ps1` | 发布前一键重建 + 自检 |

## 更新

题库随游戏版本变化。GitHub Actions 每周自动拉取最新客户端 XML 并重建（`.github/workflows/update.yml`），也可以手动触发。

本地手动更新：

```powershell
pwsh -File ./import-xml.ps1 -Rebuild -Repo __REPO__
```

题量以 `build.ps1` 打印的统计为准；加题也可以直接改 `补充题库_机制题.txt`（格式 `题目|正确答案|干扰项 / 干扰项`）再跑 `build.ps1`。

## 来源与版权

题库数据来自游戏客户端文件，经 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools) 的导出整理；游戏内容版权归原开发者所有，本仓库仅作玩家查询便利之用。
'@
$parts = $Repo -split '/'
$owner = $parts[0]
$name  = if ($parts.Count -ge 2) { $parts[1] } else { 'bqtj-data' }
$readme = $readme.Replace('__REPO__', $Repo).Replace('__OWNER__', $owner).Replace('__NAME__', $name)
[IO.File]::WriteAllText((Join-Path $base 'README.md'), $readme, (New-Object Text.UTF8Encoding($false)))

# 5. 发布前自检
""
"==== 自检 ===="
$ok = $true
$html = Join-Path $base 'index.html'
if (-not (Test-Path $html)) { "  [X] index.html 不存在"; $ok = $false }
else {
    $h = [IO.File]::ReadAllText($html, [Text.Encoding]::UTF8)
    if ($h -notmatch [regex]::Escape("cdn.jsdelivr.net/gh/$Repo@main/data.json")) { "  [X] index.html 里没写入仓库地址（-Repo 传了吗？）"; $ok = $false }
    else { "  [OK] HTML 已绑定仓库：$Repo" }
    if ($h -match 'const BASE = \[') { "  [OK] 内嵌题库仍在（离线可用）" } else { "  [X] 内嵌 BASE 丢了！离线会白屏"; $ok = $false }
}
$dp = Join-Path $base 'data.json'
try {
    $j = Get-Content $dp -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($j.items.Count -ne $j.count) { "  [X] data.json count 与 items 数不符"; $ok = $false }
    else { "  [OK] data.json：$($j.count) 题，$($j.ver)" }
} catch { "  [X] data.json 解析失败：$($_.Exception.Message)"; $ok = $false }

$b = [IO.File]::ReadAllBytes($dp)
if ($b[0] -eq 0xEF) { "  [X] data.json 带了 BOM，JS 解析会失败"; $ok = $false }
if ($Repo -like 'YOURNAME*') {
    "  [!] 仓库名还是占位符：在线自更新只能靠 GitHub Pages 自动识别，jsDelivr 源不可用"
}

# 6. 上传清单
""
"==== 要上传的文件（整个 bqtj 目录就是仓库根目录） ===="
$files = @(
    'index.html', 'data.json', '.nojekyll', 'README.md',
    '答题速查.html', '爆枪突击_每日问答题库.csv', '爆枪突击_每日问答题库.md',
    '补充题库_机制题.txt', 'build.ps1', 'import-xml.ps1', 'publish.ps1',
    '.github\workflows\update.yml',
    '原始数据_lifeAskClass_v37.4.xml', '原始数据_otherAskClass_v37.4.xml'
)
foreach ($f in $files) {
    $p = Join-Path $base $f
    if (Test-Path $p) {
        $len = (Get-Item $p).Length
        "  {0,-38} {1,8:N0} B" -f $f, $len
    } else { "  {0,-38} (缺失)" -f $f }
}
""
"==== 不用上传（内部文件） ===="
"  交接说明.md（内部笔记，想公开也可以）"
"_test_page.js 与 _test_*.txt（回归测试，可选）"
""
if ($ok) { "状态：可以发布 ✅" } else { "状态：有检查项失败 ❌，先修再传" }
""
"下一步："
"  1) 在 GitHub 建一个 public 空仓库（名字建议 bqtj-data）"
"  2) 把上面这些文件按原目录结构推到仓库根目录（.github/workflows 要保留路径）"
"  3) Settings → Pages → Source 选 main / root，等 1 分钟出网址"
"  4) 之后题库有更新，Actions 每周自动重建；也可在 Actions 页面手动 Run workflow"
