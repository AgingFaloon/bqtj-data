# 爆枪突击 · 每日问答速查

《爆枪突击》（原名《爆枪英雄》）客户端问答题库，共 617 题：

- **第一卷~第六卷**：`XMLOut_lifeAskClass`（每日问答）
- **第七卷**：`XMLOut_otherAskClass`（机制题）

数据由游戏客户端 XML 导出，每道题含**题干、正确答案、干扰项、分卷**，多选题会标出全部正确项。

## 在线打开

https://AgingFaloon.github.io/bqtj-data/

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
pwsh -File ./import-xml.ps1 -Rebuild -Repo AgingFaloon/bqtj-data
```

题量以 `build.ps1` 打印的统计为准；加题也可以直接改 `补充题库_机制题.txt`（格式 `题目|正确答案|干扰项 / 干扰项`）再跑 `build.ps1`。

## 来源与版权

题库数据来自游戏客户端文件，经 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools) 的导出整理；游戏内容版权归原开发者所有，本仓库仅作玩家查询便利之用。