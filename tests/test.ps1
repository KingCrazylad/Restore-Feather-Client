$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    rustc --edition 2021 --test src\verify.rs -o build\verify-tests.exe
    if ($LASTEXITCODE) { throw 'Rust test build failed' }
    & .\build\verify-tests.exe
    if ($LASTEXITCODE) { throw 'Rust tests failed' }
    foreach ($manifest in 'runtime\base.txt','runtime\prepared.txt') {
        $entries = Get-Content $manifest
        if ($entries.Count -ne 83) { throw "Incomplete manifest $manifest" }
        foreach ($line in $entries) {
            if ($line -cnotmatch '^[0-9A-F]{64} [a-zA-Z0-9_. /-]+$' -or
                $line.Contains('..') -or $line.Substring(65).StartsWith('/')) { throw "Invalid manifest $manifest" }
        }
    }
    foreach ($js in Get-ChildItem src -Filter '*.js') {
        node --check $js.FullName
        if ($LASTEXITCODE) { throw 'JavaScript syntax check failed' }
    }
    # Check a clean directory without starting any installed game.
    $p = Start-Process -FilePath (Resolve-Path dist\FeatherVerify.exe).Path -WorkingDirectory (Resolve-Path build).Path -WindowStyle Hidden -Wait -PassThru
    if ($p.ExitCode -ne 1) { throw 'Verifier accepted missing runtime files' }
    Write-Host 'Build checks passed'
} finally { Pop-Location }
