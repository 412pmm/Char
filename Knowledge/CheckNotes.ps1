# 按本库 AGENTS.md 附录 B 校验副本与目标库。仅替换路径，增加出错时的退出码。
param([string]$Vault, [string]$Attachments)
$ErrorActionPreference = 'Stop'
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$root = (Join-Path $Vault 'Notion\Unity Shader')
$att  = $Attachments
$files = Get-ChildItem $root -Recurse -Filter *.md
$names = @{}; foreach ($f in $files) { $names[$f.BaseName] = $true }
foreach ($f in (Get-ChildItem $Vault -Filter *.md)) { $names[$f.BaseName] = $true }   # 根目录的 AGENTS.md / README.md

$nav = @{}
foreach ($f in $files) {
  $s = [System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8)
  if ($s -match '(?m)^\s+- UnityShader/导航') { $nav[$f.BaseName] = $true }
}

$broken = @(); $fence = @(); $tag = @(); $in = @{}; $mocIn = @{}
foreach ($f in $files) { $in[$f.BaseName] = 0; $mocIn[$f.BaseName] = 0 }

foreach ($f in $files) {
  $s = [System.IO.File]::ReadAllText($f.FullName, [System.Text.Encoding]::UTF8)
  foreach ($m in [regex]::Matches($s, '(?<!!)\[\[([^\]\|#\n]+)\]\]')) {
    $leaf = ($m.Groups[1].Value.Trim() -split '/')[-1]
    if ($leaf -match '\.(png|jpg|jpeg|gif|webp)$') { continue }
    if (-not $names.ContainsKey($leaf)) { $broken += "LINK $($f.Name) -> $leaf"; continue }
    if ($leaf -ne $f.BaseName) { $in[$leaf]++; if ($nav.ContainsKey($f.BaseName)) { $mocIn[$leaf]++ } }
  }
  foreach ($m in [regex]::Matches($s, '!\[\[([^\]\|#]+)')) {
    $img = $m.Groups[1].Value.Trim()
    if (-not (Test-Path (Join-Path $att $img))) { $broken += "IMG $($f.Name) -> $img" }
  }
  if ((([regex]::Matches($s, '(?m)^\s*```')).Count % 2) -ne 0) { $fence += $f.Name }

  $lines = [System.IO.File]::ReadAllLines($f.FullName, [System.Text.Encoding]::UTF8)
  $close = -1
  for ($i = 1; $i -lt $lines.Count; $i++) { if ($lines[$i] -eq '---') { $close = $i; break } }
  if ($close -lt 0) { $tag += "$($f.Name): 无 frontmatter"; continue }
  $ti = -1
  for ($i = 1; $i -lt $close; $i++) { if ($lines[$i] -eq 'tags:') { $ti = $i; break } }
  if ($ti -lt 0) { $tag += "$($f.Name): 无 tags"; continue }
  $j = $ti + 1; $found = 0
  while ($j -lt $close -and $lines[$j].StartsWith('  - ')) {
    $v = $lines[$j].Substring(4)
    if (-not $v.StartsWith('UnityShader/')) { $tag += "$($f.Name): $v" }
    $found++; $j++
  }
  if ($found -eq 0) { $tag += "$($f.Name): 空 tags" }
}

$orphans = $in.GetEnumerator() | Where-Object { $_.Value -eq 0 -and $_.Key -ne 'Unity Shader' }
$notInMoc = $mocIn.GetEnumerator() | Where-Object { $_.Value -eq 0 -and -not $nav.ContainsKey($_.Key) -and $_.Key -ne 'Unity Shader' }

"文件总数: $($files.Count)"
"断链/缺图: $($broken.Count)";  $broken  | Sort-Object -Unique
"围栏不配对: $($fence.Count)";  $fence
"标签问题: $($tag.Count)";      $tag
"孤立笔记: $($orphans.Count)";  $orphans | ForEach-Object { $_.Key }
"未被 MOC 收录: $($notInMoc.Count)"; $notInMoc | ForEach-Object { $_.Key }
if ($broken.Count -or $fence.Count -or $tag.Count -or $orphans -or $notInMoc) { exit 1 }
