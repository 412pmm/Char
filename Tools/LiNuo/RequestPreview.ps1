# Send one fixed preview request to the running Char editor. No new Unity process.
[CmdletBinding()]
param([switch]$NoWait, [ValidateSet("Eyes","Studio","ExpressionDraft","Expressions","SideLights","Ada","AdaFilm","HairChecks","HairFilm","AdaExpressionChecks","AdaExpressions","AdaChecks","AdaBlueRed","FaceShadows","ExpressionPanel")][string]$Motion, [ValidateRange(5,600)][int]$TimeoutSeconds=120)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
if (!(Test-Path -LiteralPath (Join-Path $root 'Temp\UnityLockfile'))) {
    throw 'Open Char in Unity first.'
}
$dir = Join-Path $root 'Library\LiNuoPreview'
[void][IO.Directory]::CreateDirectory($dir)
$request = Join-Path $dir 'request'
$status = Join-Path $dir 'status'
$id = [guid]::NewGuid().ToString('N')
$temp = Join-Path $dir ($id+'.tmp')
try {
    if ($Motion) {
        if (Test-Path -LiteralPath $request) { throw 'A preview request is pending.' }
        $view=@('Eyes','Studio','ExpressionDraft','Expressions','SideLights','Ada','AdaFilm','HairChecks','HairFilm','AdaExpressionChecks','AdaExpressions','AdaChecks','AdaBlueRed','FaceShadows','ExpressionPanel') | Where-Object { $_ -eq $Motion }
        [IO.File]::WriteAllText((Join-Path $dir 'motion'),"$id $view")
    }
    [IO.File]::WriteAllText($temp,$id)
    [IO.File]::Move($temp,$request)
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
Write-Output "Requested $id"
if ($NoWait) { return }
$timer = [Diagnostics.Stopwatch]::StartNew()
$previous = ''
while ($timer.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
    Start-Sleep -Milliseconds 500
    if (!(Test-Path -LiteralPath $status)) { continue }
    try { $line = [IO.File]::ReadAllText($status) } catch [IO.IOException] { continue }
    if (!$line.StartsWith("$id ") -or $line -eq $previous) { continue }
    $previous = $line
    Write-Output $line
    if ($line -eq "$id DONE") { return }
    if ($line.StartsWith("$id ERROR")) { throw $line }
}
throw 'Preview pending. Check Unity edit mode and Console. Unprocessed requests expire after 10 minutes.'