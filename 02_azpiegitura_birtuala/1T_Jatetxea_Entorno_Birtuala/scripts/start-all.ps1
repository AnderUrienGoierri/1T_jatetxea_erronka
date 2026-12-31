# scripts/start-all.ps1
# Docker edukiontzi guztiak erroko docker-compose.yml bidez altxatzeko scripta

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RepoRoot = (Get-Item $ScriptDir).Parent.Parent.Parent.FullName

Set-Location $RepoRoot

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "         1T JATETXEA - DOCKER ENTORNOA ABIARAZTEN         " -ForegroundColor Yellow
Write-Host "==========================================================" -ForegroundColor Cyan

docker info > $null 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Warning "Docker Desktop ez dago martxan! Mesedez ireki Docker Desktop aplikazioa lehenik."
    exit 1
}

Write-Host "Docker Compose martxan jartzen ($RepoRoot\docker-compose.yml)..." -ForegroundColor Green
docker compose up -d --build

Write-Host ""
Write-Host "Edukiontzien egoera:" -ForegroundColor Cyan
docker compose ps

Write-Host ""
Write-Host "Sarbide puntuak:" -ForegroundColor Yellow
Write-Host "  - MySQL 8.4 Datu-Basea: 127.0.0.1:3308"
Write-Host "  - Admin IT (Rust):      http://127.0.0.1:5001/"
Write-Host "  - Admin IT (.NET):      http://127.0.0.1:5000/"
Write-Host "  - ASP.NET Core API:     http://localhost:5050/api/v1 (eta /health)"
Write-Host "  - Web PHP Frontend:     http://localhost:8085"
Write-Host "  - Barne Txat (NDJSON):  localhost:5555"
Write-Host "  - Sukaldea KDS Web TV:  http://localhost:8086"
Write-Host "  - Odoo 17 ERP:          http://localhost:8070"
Write-Host "  - phpMyAdmin:           http://127.0.0.1:8081"
Write-Host "  - Adminer (PostgreSQL): http://127.0.0.1:8082"
Write-Host "==========================================================" -ForegroundColor Cyan
