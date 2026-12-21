param([string]$Liste, [string]$Uebers, [string]$Von, [string]$Nach, [string[]]$Ohne)
$orig=New-Object Collections.Hashtable ([StringComparer]::Ordinal); foreach($z in [IO.File]::ReadAllLines($Liste)){ $p=$z.Split("`t"); $orig[$p[0]]=$p[2] }
$map=New-Object Collections.Hashtable ([StringComparer]::Ordinal); foreach($z in [IO.File]::ReadAllLines($Uebers)){ if(-not $z){continue}; $p=$z.Split("`t",2); $o=$orig[$p[0]]; $u=$p[1]; if($o.EndsWith(" ") -and -not $u.EndsWith(" ")){ $u+=" " }; $map[$o]=$u }
New-Item -ItemType Directory $Nach -Force | Out-Null
foreach($f in Get-ChildItem $Von -File){ if($f.Extension -ne ".cs"){ Copy-Item $f.FullName (Join-Path $Nach $f.Name) -Force; continue }; $txt=[IO.File]::ReadAllText($f.FullName)
  if($f.Extension -eq '.cs' -and $Ohne -notcontains $f.Name){
    $txt=[regex]::Replace($txt,'(\$@?|@\$?)?"((?:[^"\\\r\n]|\\.)*)"',{ param($m) if($m.Groups[1].Value){ return $m.Value }; $v=$m.Groups[2].Value; if($map.ContainsKey($v)){ $v=$map[$v] } else { $v=$v.Replace([string][char]0x201C,[string][char]0x201D).Replace([string][char]0x201E,[string][char]0x201C) }; '"'+$v+'"' }) }
  [IO.File]::WriteAllText((Join-Path $Nach $f.Name),$txt,(New-Object Text.UTF8Encoding $true)) }
"Einträge: $($map.Count)"