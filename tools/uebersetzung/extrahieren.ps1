param([string]$Von, [string]$Aus)
$seen=New-Object Collections.Specialized.OrderedDictionary ([StringComparer]::Ordinal)
foreach($f in Get-ChildItem $Von -Filter *.cs -Recurse | ? { $_.FullName -notmatch '\\(obj|bin)\\' }){ $t=[IO.File]::ReadAllText($f.FullName)
  foreach($mm in [regex]::Matches($t,'(\$@?|@\$?)?"((?:[^"\\\r\n]|\\.)*)"')){ if($mm.Groups[1].Value){continue}; $v=$mm.Groups[2].Value; if($v -match '[A-Za-zÄÖÜäöüß]{2}' -and -not $seen.Contains($v)){ $seen[$v]=$f.Name } } }
$i=0; $out=foreach($k in $seen.Keys){ $i++; "$i`t$($seen[$k])`t$k" }; [IO.File]::WriteAllLines($Aus,$out,(New-Object Text.UTF8Encoding $false)); "$i Strings -> $Aus"
# interpolierte Strings melden
foreach($f in Get-ChildItem $Von -Filter *.cs -Recurse){ $c=([regex]::Matches([IO.File]::ReadAllText($f.FullName),'\$@?"')).Count; if($c){ "  $($f.Name): $c interpolierte Strings" } }