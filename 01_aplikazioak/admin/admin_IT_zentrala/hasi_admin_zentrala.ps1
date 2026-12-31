$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$serverDir = Join-Path $scriptDir "server\Jatetxea.AdminZentrala"
$csproj = Join-Path $serverDir "Jatetxea.AdminZentrala.csproj"
$releaseDll = Join-Path $serverDir "bin\Release\net10.0\Jatetxea.AdminZentrala.dll"
$debugDll = Join-Path $serverDir "bin\Debug\net10.0\Jatetxea.AdminZentrala.dll"

if ([string]::IsNullOrWhiteSpace($env:ADMIN_IT_BIND_HOST)) {
    $env:ADMIN_IT_BIND_HOST = "127.0.0.1"
}

Write-Host "Oharra: Rust mahaigaineko aplikazioa (:5001) da bitar ofiziala."
Write-Host ".NET 10 web zerbitzaria abiarazten: http://$($env:ADMIN_IT_BIND_HOST):5000"

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "Ez da dotnet CLI aurkitu PATH-ean. Instalatu .NET 10 SDK."
}

Push-Location $serverDir
try {
    if (Test-Path -LiteralPath $releaseDll) {
        dotnet $releaseDll
    } elseif (Test-Path -LiteralPath $debugDll) {
        dotnet $debugDll
    } elseif (Test-Path -LiteralPath $csproj) {
        dotnet run --project $csproj
    } else {
        throw "Ez da Jatetxea.AdminZentrala proiektua aurkitu: $csproj"
    }
}
finally {
    Pop-Location
}
