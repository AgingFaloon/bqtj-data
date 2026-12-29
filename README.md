# 爆枪突击 · 每日问答速查 Plus 1.2

[在线打开每日问答速查](https://agingfaloon.github.io/bqtj-data/)　·　[下载离线 HTML](https://github.com/AgingFaloon/bqtj-data/raw/refs/heads/main/index.html)　·　[下载完整项目](https://github.com/AgingFaloon/bqtj-data/archive/refs/heads/main.zip)

双击 **答题速查.html** 或 **index.html** 即可。任选一个复制到其他电脑，离线也能用，无需安装程序。两份网页内容相同。

## Windows 桌面助手 1.1

[下载含桌面助手的完整 ZIP](https://github.com/AgingFaloon/bqtj-data/archive/refs/heads/main.zip)　·　[使用说明](desktop/使用说明.txt)　·　[桌面版源码](desktop/src/)

在 Windows 10 或 11 x64 上完整解压，进入 `desktop`，双击 **爆枪答题助手.exe**。请保留同目录下的两个 DLL 和 `ocr` 文件夹。右上角显示绿色「离线增强」后，打开游戏的「趣味问答」，让游戏窗口保持在前台。

助手在本机识别题干和选项，标出匹配项，由玩家自行勾选和提交。桌面版内置 619 道题和 65 项技能，使用构建时的题库快照。网页版的自动更新不会修改桌面版。

## 试试这些搜索

| 输入或操作 | 预期结果 |
| --- | --- |
| 复制 | 小美的技能复制题，答案为潮汐护甲 |
| #618 或 回血 | 手加题「馈赠」。普通模式下可点开答案解析和 4 个技能对照 |
| 金刚钻 狂暴 反制 | 第 619 题，切换到英雄技能可同时查看三项 |
| 不具有 省弹 金刚钻 狂暴 反制 | 缩小到「反制」，也可查到手加题 |
| 不具有 防御力 | 未列出该效果的技能单列，另有缺少标签的技能待核实 |
| 小樱 金刚钻 | 查询角色与技能的关系 |
| 冷却时间 | 在说明中匹配馈赠 |
| 十年币 | 查看全部答对额外奖励的配置 |

- 搜题支持空格分词、题号、拼音首字母和少量错字。先匹配题干，再匹配答案和干扰项。原始选项用空格、斜线、空格分隔，检索时各自独立。某题有多条可用答案时，根据游戏实际显示的选项判断。
- 手动选中分类后可在该类内继续搜索。按 Esc 或点输入框的清空键重回自动分类。按 / 聚焦，Enter 保存搜索词。偏好和最近 5 条有效检索只保存在当前浏览器，设置中可清除。精简模式隐藏干扰项、解析和技能对照入口。
- 英雄技能页能选择角色和效果。选择具体效果后可点「排除此效果」。点卡片中的标签或角色会以该项重新筛选。无标签不代表不具有某效果，手加题的答案来自本地记录。
- 答题奖励列出 10 条基础和 7 条全对配置。原表未解释小数单位，不推算实际发放数量或掉落概率。

## 核对基线

上游 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools/tree/4be5bb1990f9462b3cf290fff43165c451e344b6) 的 2026-12-25 快照，游戏数据标签 v37.5。2026-12-21 是上游 v37.5 更新提交日期。版本日期不代表本页构建日期。未在游戏内逐题验证。

| 内容 | 来源与范围 |
| --- | --- |
| 619 题 | lifeAskClass 541 题、otherAskClass 76 题、手加 2 题。旧版 v37.4 XML 两份与 v37.5 题目一致，保留原始文件名 |
| 技能与角色 | heroClass 的 studyCnNameArr 和 p1SkillArr 分开保留，8 条角色记录共 144 项学习关联。小美在敌方节点。仅代表配置记录 |
| 技能详情 | 286、184、327、398、126 号表的 heroSkill 节点。65 个技能，54 个有标签，64 个有说明。「隐身」没有可靠英雄版定义，不套用同名肉鸽技能 |
| 答题奖励 | askGiftClass 的 askBaseGift 与 askExtraGift，物品名来自 thingsClass。纪念币、十年币对应 201、54 号表 |
| 解析 | 5 道机制或手加题。题干和正确答案同时匹配才附加说明 |

## 线上更新

启动时先显示内嵌内容或经校验的本机缓存，设置中可关掉自动检查。只请求数据文件，不上传搜索内容。托管时优先尝试同目录 data.json，然后尝试 jsDelivr、GitHub Raw 和 Pages。独立版沿用 AgingFaloon/bqtj-data 的 main 分支。数据可刷新，页面代码升级需重新取得新版 HTML。

发布时请一并更新同一版本的 index.html、答题速查.html 和 data.json。只在本机打开网页不会改写远端。若换仓库，构建时指定真实的 -Repo 用户名/仓库名。原 1.1 页能接收完整题库和标签，需使用 1.2 的页面才能看到扩展信息。

schema 2 同步题目、技能、角色、说明和奖励。新版数据缺少技能或奖励将被拒绝。旧格式没有这些字段时，会保留现有扩展信息，并显示沿用的时间。校验还检查版本、日期、生成时间、重复项和字段完整性，阻止回退。更换版本或确定删题时，请核对后人工调整基线并重新发布完整页面。

## 维护与测试

用 PowerShell 7 和 Node.js 18 或以上版本，在副本中操作。直接打开网页不需要运行脚本。

~~~powershell
# 用随包 XML 只读校验两份问答库
pwsh -NoProfile -File ./import-xml.ps1 -Local -Verify
# 从本地维护文件生成完整页面及 JSON，并运行测试
pwsh -NoProfile -File ./build.ps1
node test.js
# 指向上游仓库的 xml 目录，先核对再决定是否重建
pwsh -NoProfile -File ./import-xml.ps1 -XmlDir ../bqtj-wiki-tools/xml -Verify
pwsh -NoProfile -File ./import-xml.ps1 -XmlDir ../bqtj-wiki-tools/xml -Rebuild -Repo AgingFaloon/bqtj-data
~~~

- 日常改动编辑答题速查.html 的数据标记以外部分，index.html 为生成文件。主库来自 CSV 前六卷，机制卷来自补充题库_机制题.txt。手加题库.txt 的每行格式为 题干|正确项|其他项。相同题干不同答案或选项会停止构建。
- 上游导入会覆盖 CSV、机制题和生成的技能文件。请保留手加题库.txt、题目解析.json、技能摘要.json。技能摘要按内部名和原始说明核对，原文变更后回退到清理后的新说明，按提示复核。技能与奖励.json 为构建输入，英雄技能效果.txt 为便于检查的导出表。
- 无本地上游目录时可使用 pwsh -File ./import-xml.ps1 -Rebuild 联网拉取。自动任务按周一北京时间 11 时 17 分安排，从同一上游提交读取 XML。仅在启用 Actions 并允许写入的仓库执行发布。遇到抓取、构建、校验或测试失败会停止自动发布。确认新游戏版本后手工更新 version.json。
- 测试使用 Node 模拟页面、存储和网络。覆盖全库题干排序、中文选词、搜索、技能、奖励、加载、精简模式和模拟更新。若上游移除原题、调整角色或标签，先核对变化再更新对应测试。

## 来源与版权

题库数据来自游戏客户端文件，经 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools) 的导出整理。游戏内容版权归原开发者所有，本仓库仅作玩家查询便利之用。
