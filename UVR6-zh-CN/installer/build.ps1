param([switch]$Test)
$ErrorActionPreference='Stop'
Push-Location (Split-Path $PSScriptRoot)
try {
    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    $argsCommon = @('/nologo','/optimize+','/platform:anycpu','/reference:Microsoft.CSharp.dll','/resource:LICENSE,LICENSE','/resource:LICENSE-UVR,LICENSE-UVR','/resource:uvr6_zh.qm,uvr6_zh.qm','/resource:qtbase_zh.qm,qtbase_zh.qm','/resource:SHA256SUMS,SHA256SUMS','installer\Setup.cs')
    New-Item releases -ItemType Directory -Force | Out-Null
    $exe='releases\UVR6-zh-CN-v1.2.1-Setup.exe'
    & $compiler /target:winexe /win32manifest:installer\app.manifest "/out:$exe" @argsCommon
    if ($LASTEXITCODE) { throw 'Build failed' }
    (Get-FileHash $exe).Hash.ToLowerInvariant() + '  ' + (Split-Path $exe -Leaf) | Set-Content "$exe.sha256" -Encoding ascii
    if ($Test) {
        New-Item workbench -ItemType Directory -Force | Out-Null
        & $compiler /target:exe /main:Tests /out:workbench\Tests.exe @argsCommon installer\Tests.cs
        if ($LASTEXITCODE) { throw 'Test build failed' }
        & .\workbench\Tests.exe
        if ($LASTEXITCODE) { throw 'Tests failed' }
    }
} finally { Pop-Location }
