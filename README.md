# 爆枪突击 · 每日问答

[在线速查](https://agingfaloon.github.io/bqtj-data/)　·　[下载离线网页](https://github.com/AgingFaloon/bqtj-data/raw/refs/heads/main/index.html)　·　[下载 Windows 助手 1.1.1](https://github.com/AgingFaloon/bqtj-data/releases/download/v1.1.1/BQTJ-Assistant-1.1.1-win-x64.zip)

**网页版 Plus 1.2** 支持按题干、答案、题号或技能检索。下载 `index.html` 后可直接双击，离线也能查题。试试输入 `#618` 或 `金刚钻 狂暴 反制`。

**桌面助手 1.1.1** 适用于 Windows 10 / 11 x64。请从 [Releases](https://github.com/AgingFaloon/bqtj-data/releases/tag/v1.1.1) 下载 `BQTJ-Assistant-1.1.1-win-x64.zip`。完整解压后双击 **爆枪答题助手.exe**，保留两个 DLL 和 `ocr` 文件夹。右上角显示绿色「离线增强」后，打开游戏的「趣味问答」，让游戏窗口保持在前台。GitHub 的 Code → Download ZIP 只提供源码。

助手在本机识别题干和选项，标出匹配项，由玩家自行勾选和提交。桌面版内置 619 道题和 65 项技能。网页版更新不会改变已安装的桌面版。程序未签名，使用前可在 [发布页](https://github.com/AgingFaloon/bqtj-data/releases/tag/v1.1.1) 核对 ZIP 的 SHA-256。

[使用说明](desktop/使用说明.txt)　·　[桌面版源码](desktop/src/)　·　[组件来源](desktop/组件来源.txt)

1.1.1 修复了第 618、619 题反向提问时沿用原选项导致的漏答。遇到多效果或排除式复合问法，助手无法可靠判断时不标绿，请自行核对。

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

发布时请一起更新 index.html 和 data.json。只在本机打开网页不会改写远端。若换仓库，构建时指定真实的 -Repo 用户名/仓库名。原 1.1 页能接收完整题库和标签，需使用 1.2 的页面才能看到扩展信息。

schema 2 同步题目、技能、角色、说明和奖励。新版数据缺少技能或奖励将被拒绝。旧格式没有这些字段时，会保留现有扩展信息，并显示沿用的时间。校验还检查版本、日期、生成时间、重复项和字段完整性，阻止回退。更换版本或确定删题时，请核对后人工调整基线并重新发布完整页面。

## 维护与测试

网页和桌面版构建时共用根目录的 `data.json`。网页代码直接编辑 `index.html`，保留其中的自动生成数据区。在线地址和旧版客户端检查更新的地址保持不变。

| 路径 | 用途 |
| --- | --- |
| [data/](data/) | 题库 CSV、补充题、手加题、技能、奖励、解析与版本信息 |
| [data/archive/](data/archive/) | 可用于离线校验的两份 XML 快照 |
| [desktop/](desktop/) | C# 源码、图标、使用说明和第三方组件来源 |
| [scripts/](scripts/) | 网页构建、数据导入、桌面版编译 |
| [tests/](tests/) | 网页自检、桌面版匹配测试、录屏测试和旧版对照代码 |

### 网页与题库

在仓库根目录使用 PowerShell 7 和 Node.js 18 或更高版本。

~~~powershell
# 只读校验本地 XML 与现有题库
pwsh -File ./scripts/import-xml.ps1 -Local -Verify
# 重新生成网页、题库、CSV 和便于阅读的 Markdown 导出表
pwsh -File ./scripts/build.ps1
node ./tests/web.js
~~~

主库取自 CSV 的前六卷，第七卷取自 `补充题库_机制题.txt` 与 `手加题库.txt`。手加题每行按 `题干|正确项|其他项` 填写。同题干的答案或选项冲突会中止构建。手加题、题目解析与技能摘要均在 `data/` 内单独维护。

[题库自动同步](.github/workflows/update.yml) 每周一北京时间 11:17 从同一个上游提交导入数据，先校验再发布。改动同步脚本或工作流时会试跑，试跑不推送题库。确认新游戏版本后手动更新 `data/version.json`。生成的题库 Markdown、技能效果文本和临时 XML 仅供本地核对。

如需手动导入，先在副本中执行。重建会更新 CSV、机制题、技能与奖励、页面和在线题库。技能说明原文变化时请复核摘要。若上游删题或修改标签，先核实再调整测试。

~~~powershell
pwsh -File ./scripts/import-xml.ps1 -XmlDir ../bqtj-wiki-tools/xml -Verify
pwsh -File ./scripts/import-xml.ps1 -XmlDir ../bqtj-wiki-tools/xml -Rebuild -Repo AgingFaloon/bqtj-data
node ./tests/web.js
~~~

### Windows 桌面助手

需要 .NET Framework 4.8 和 Windows SDK。只运行匹配测试无需模型。要启用离线增强识别，请把发布包中的两个 DLL、`ocr/` 和 `licenses/` 复制到 `desktop/`。编译后的 EXE 也在这里。录屏测试可追加 `-Frames` 和样本目录，样本格式见[说明](desktop/使用说明.txt)。

~~~powershell
pwsh -File ./tests/desktop/测试匹配.ps1
pwsh -File ./scripts/build-desktop.ps1 -Test
~~~

向玩家分发时请将 EXE、两份 DLL、`ocr/`、`licenses/` 和使用说明一起打包，附在对应版本的 Release。第三方许可和声明随完整包提供。

## 来源与版权

题库数据来自游戏客户端文件，经 [zzl-Jiang/bqtj-wiki-tools](https://github.com/zzl-Jiang/bqtj-wiki-tools) 的导出整理。游戏内容版权归原开发者所有，本仓库仅作玩家查询便利之用。
