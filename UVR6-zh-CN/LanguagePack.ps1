#requires -Version 5.1
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Root,
    [ValidateSet('Install','Remove','Check')][string]$Action = 'Check'
)
$ErrorActionPreference = 'Stop'
$dir = Join-Path $Root 'uvr6\ui\translations'
$template = Join-Path $dir 'uvr6_template.ts'
if (!(Test-Path -LiteralPath (Join-Path $Root 'UVR.exe') -PathType Leaf)) { throw '请指定包含 UVR.exe 的安装目录。' }
if ($Action -ne 'Remove' -and (Get-FileHash -LiteralPath $template).Hash -ne '0A525AE62B5985181E043119F1A92BD615845211F8CEAC1CD9703EAA92E47F00') {
    throw 'UVR 模板版本不符，未安装。请先核对版本。'
}
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SHA256SUMS')
$changes = foreach ($file in 'uvr6_zh.qm','qtbase_zh.qm') {
    $src = Join-Path $PSScriptRoot $file
    $dest = Join-Path $dir $file
    $hash = (Get-FileHash -LiteralPath $src).Hash
    if ($manifest -notcontains "$hash  $file") { throw "发布包校验失败：$file" }
    $exists = Test-Path -LiteralPath $dest
    if ($exists -and (Get-FileHash -LiteralPath $dest).Hash -ne $hash) { throw "已有不同版本，拒绝覆盖或删除：$dest" }
    Write-Host "$file 已安装: $exists"
    if (($Action -eq 'Install' -and !$exists) -or ($Action -eq 'Remove' -and $exists)) {
        [PSCustomObject]@{Source=$src;Target=$dest}
    }
}
$done = @()
try {
    foreach ($item in $changes) {
        if ($Action -eq 'Install') { [IO.File]::Copy($item.Source,$item.Target,$false) }
        else { [IO.File]::Delete($item.Target) }
        $done += $item
    }
} catch {
    foreach ($item in $done) {
        if ($Action -eq 'Install') { [IO.File]::Delete($item.Target) }
        else { [IO.File]::Copy($item.Source,$item.Target,$false) }
    }
    throw
}
Write-Host "$Action 完成。变更文件数：$($done.Count)"
