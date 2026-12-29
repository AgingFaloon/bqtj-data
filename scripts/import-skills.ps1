#requires -Version 7.0
# 仅匹配 heroSkill 下的直接子技能，排除链接、成长嵌套和同名肉鸽技能。
param([string]$XmlDir='', [switch]$Verify, [string]$Ref='main')
$ErrorActionPreference='Stop'
$base = Join-Path (Split-Path -Parent $PSScriptRoot) 'data'
if ($Ref -notmatch '^(main|[0-9a-f]{40})$') { throw '上游版本无效' }
function Read-ConfigXml([string]$file) {
    if ($XmlDir) {
        $s=[IO.File]::ReadAllText((Resolve-Path -LiteralPath (Join-Path $XmlDir $file)).Path)
    } else {
        $project='zzl-Jiang/bqtj-wiki-tools'
        $s=$null
        foreach ($url in "https://raw.githubusercontent.com/$project/$Ref/xml/$file","https://cdn.jsdelivr.net/gh/$project@$Ref/xml/$file") {
            try {
                $r=Invoke-WebRequest -Uri $url -TimeoutSec 30
                $s=if($r.Content -is [byte[]]){[Text.Encoding]::UTF8.GetString($r.Content)}else{[string]$r.Content}
                if ($s.Contains('<data>') -and $s.Contains('</data>')) { break }
                $s=$null
            } catch { Write-Warning "$file 下载失败，尝试备用源" }
        }
        if (!$s) { throw "无法载入 $file" }
    }
    # 上游部分注释使用连续连字符，保留其余正文。禁止 DTD 与外部解析。
    if ($s -match '<!DOCTYPE') { throw "不支持 DTD $file" }
    $xml=[xml]::new()
    $xml.XmlResolver=$null
    $xml.LoadXml(($s.TrimStart([char]0xfeff) -replace '(?s)<!--.*?-->',''))
    return $xml
}
$hero=Read-ConfigXml '76_XMLOut_heroClass.bin'
$who=@{}
foreach ($body in $hero.SelectNodes('/data/father/body[studyCnNameArr or p1SkillArr]')) {
    $role=$body.GetAttribute('name')
    if ($body.ParentNode.GetAttribute('name') -eq 'enemy') { $role+='（敌方）' }
    foreach ($tag in 'studyCnNameArr','p1SkillArr') {
        $field=if($tag -eq 'studyCnNameArr'){'h'}else{'p'}
        foreach ($part in ([string]$body.$tag -split '[,，]')) {
            $n=$part.Trim()
            if (!$n) { continue }
            if (!$who[$n]) { $who[$n]=@{h=@();p=@()} }
            if ($who[$n][$field] -notcontains $role) { $who[$n][$field]+=$role }
        }
    }
}
$summary=Get-Content (Join-Path $base '技能摘要.json') -Encoding utf8 -Raw | ConvertFrom-Json -AsHashtable
$defs=@{}
foreach ($file in '286_XMLOut_heroSkillClass.bin','184_XMLOut_wenJieSkillClass.bin','327_XMLOut_yingSkillClass.bin','398_XMLOut_xinLingSkillClass.bin','126_XMLOut_doctorSkillClass.bin') {
    $doc=Read-ConfigXml $file
    foreach ($node in $doc.SelectNodes('/data/father[@name="heroSkill"]/skill')) {
        $n=([string]$node.SelectSingleNode('cnName').InnerText).Trim()
        if (!$who[$n]) { continue }
        $key=([string]$node.SelectSingleNode('name').InnerText).Trim()
        $desc=([string]$node.SelectSingleNode('description').InnerText).Trim()
        if (!$key -or !$desc -or $defs[$n]) { throw "英雄技能 $n 的名称、说明或唯一性需要核对" }
        if ($summary[$key] -and $summary[$key].original -ceq $desc) {
            $desc=$summary[$key].short
        } else {
            Write-Warning "技能 $n 有新说明，采用上游文本，请更新技能摘要.json"
            $desc=($desc -replace '\{/?font[^}]*\}','' -replace '\{n\}',' ' -replace '\[[^]]+\]','（随等级变化）').Trim()
        }
        $tags=@(([string]$node.effectInfoArr -split '[,，]') | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        $defs[$n]=@{id=$key;desc=$desc;e=$tags}
    }
}
$names=[string[]]@($who.Keys)
[Array]::Sort($names,[StringComparer]::Ordinal)
$rows=@(foreach ($n in $names) {
    $d=$defs[$n]
    if (!$d) {
        if ($n -ne '隐身') { throw "未找到英雄技能 $n 的定义，请核对新技能表" }
        $d=@{id='';desc='';e=@()}
    }
    [ordered]@{n=$n;e=$d.e;h=$who[$n].h;p=$who[$n].p;id=$d.id;desc=$d.desc}
})
if ($rows.Count -lt 65 -or @($rows|Where-Object {$_.e.Count}).Count -lt 54) { throw '角色或技能配置不完整' }
$things=Read-ConfigXml '82_XMLOut_thingsClass.bin'
$labels=@{anniCoin='纪念币';tenCoin='十年币'}
foreach ($thing in $things.SelectNodes('/data/father/things[name and cnName]')) {
    $labels[$thing.SelectSingleNode('name').InnerText]=$thing.SelectSingleNode('cnName').InnerText
}
$gift=Read-ConfigXml '129_XMLOut_askGiftClass.bin'
$rewards=@(foreach($key in 'askBaseGift','askExtraGift') {
    $group=$gift.SelectSingleNode("/data/normal/one[@name='$key']")
    $entries=@(foreach ($node in $group.SelectNodes('gift')) {
        $kind,$id,$value=$node.InnerText.Trim().Split(';')
        if (!$labels[$id] -or $value -notmatch '^\d+(\.\d+)?$') { throw "请核对奖励条目 $id" }
        [ordered]@{n=$labels[$id];value=$value}
    })
    if (!$entries.Count) { throw "奖励缺失 $key" }
    [ordered]@{id=$key;items=$entries}
})
$results=[ordered]@{}
$results['技能与奖励.json']=ConvertTo-Json -InputObject ([ordered]@{skills=$rows;rewards=$rewards}) -Depth 8
$lines=@('# 英雄技能效果表，自动生成。空标签不代表没有效果。','# 格式为 技能名|效果1,效果2')
foreach($r in $rows){ $lines+=($r.n+'|'+($r.e -join ',')) }
$results['英雄技能效果.txt']=$lines -join [char]10
foreach ($key in $results.Keys) {
    $path=Join-Path $base $key
    $s=$results[$key].Replace([string][char]13,'').TrimEnd()+[char]10
    if ($Verify) {
        if (!(Test-Path -LiteralPath $path) -or [IO.File]::ReadAllText($path).Replace([string][char]13,'') -cne $s) { throw "校验不一致 $key" }
    } else { [IO.File]::WriteAllText($path,$s) }
}
Write-Host "技能 $($rows.Count) 个，英雄技能说明 $($defs.Count) 条，基础与全对奖励 $($rewards[0].items.Count) + $($rewards[1].items.Count) 项。"
