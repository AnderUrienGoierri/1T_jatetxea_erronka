$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $scriptDir
try {
    Write-Host "1T Jatetxea - IT Kontrol Zentrala (Rust) release eraikuntza abiarazten..."
    cargo build --release
    if ($LASTEXITCODE -ne 0) {
        throw "cargo build --release komandoak huts egin du (kodea: $LASTEXITCODE)."
    }

    $exePath = Join-Path $scriptDir "target\release\admin_it_zentrala_rust.exe"
    if (-not (Test-Path -LiteralPath $exePath)) {
        throw "Ez da exekutagarria aurkitu eraikuntzaren ondoren: $exePath"
    }

    $sizeMb = [Math]::Round((Get-Item -LiteralPath $exePath).Length / 1MB, 2)
    Write-Host "Release eraikuntza amaituta."
    Write-Host "Irteerako fitxategia: $exePath ($sizeMb MB)"
}
finally {
    Pop-Location
}
