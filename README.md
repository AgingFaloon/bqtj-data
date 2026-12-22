# 爆枪突击 · 每日问答速查

《爆枪突击》（原名《爆枪英雄》）客户端问答题库 + 手加机制题，共 619 题：

- **第一卷~第六卷**：`XMLOut_lifeAskClass`（每日问答）
- **第七卷**：`XMLOut_otherAskClass`（机制题）
- **手加题库**：`手加题库.txt`（从游戏里看到、XML 没收录的题）

数据由游戏客户端 XML 导出，每道题含**题干、正确答案、干扰项、分卷**，多选题会标出全部正确项。

另有**英雄技能效果速查**：页面搜索框里输入技能名或效果（如「减少弹药消耗」「回复生命值」），会列出具有 / 不具有该效果的英雄技能，用来答“以下哪个英雄技能不具有X效果”这类题（数据来自客户端 `heroSkillClass` 等技能表的 `effectInfoArr`）。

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
| `手加题库.txt` | 人工补充题（不会被自动同步覆盖） |
| `英雄技能效果.txt` | 英雄技能 → 效果标签对照表 |
| `import-xml.ps1` | 从客户端 XML 重新生成主库 CSV / 机制题 txt |
| `import-skills.ps1` | 从客户端 XML 重新生成英雄技能效果表 |
| `build.ps1` | 重建 CSV / MD / data.json / HTML |

## 更新

题库随游戏版本变化。GitHub Actions 每周自动拉取最新客户端 XML 并重建（`.github/workflows/update.yml`），也会顺带刷新英雄技能效果表（`import-xml.ps1 -Rebuild` 会自动调用 `import-skills.ps1`）；也可以手动触发。

本地手动更新：

```powershell
pwsh -File ./import-xml.ps1 -Rebuild -Repo AgingFaloon/bqtj-data
```

题量以 `build.ps1` 打印的统计为准；XML 里没有的题，写进 `手加题库.txt`（格式 `题目|正确答案|干扰项 / 干扰项`）再跑 `build.ps1`。注意别改 `补充题库_机制题.txt`——它会被 `import-xml.ps1` 自动覆盖。

## 来源与版权

题库数据来自游戏客户端文件，经 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools) 的导出整理；游戏内容版权归原开发者所有，本仓库仅作玩家查询便利之用。