<#
.SYNOPSIS
    Local development bootstrap script for Dental Clinic Management System (DCMS).
#>
param(
    [switch]$SkipMigration,
    [switch]$SkipTests,
    [switch]$RunApi
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "=== DCMS Local Bootstrap ===" -ForegroundColor Cyan
dotnet --version

$apiProject = "src/DentalClinic.API"
$infraProject = "src/DentalClinic.Infrastructure"

Write-Host "1. Restoring & Building Solution..." -ForegroundColor Yellow
dotnet restore DentalClinic.slnx
dotnet build DentalClinic.slnx --no-restore

if (-not $SkipTests) {
    Write-Host "2. Running xUnit Test Suite..." -ForegroundColor Yellow
    dotnet test tests/DentalClinic.Tests/DentalClinic.Tests.csproj --no-build
}

if (-not $SkipMigration) {
    Write-Host "3. Checking User Secrets & Applying SQL Server Migrations..." -ForegroundColor Yellow
    dotnet user-secrets init --project $apiProject | Out-Null
    Write-Host "   Tip: Set Jwt:Key (>=32 chars) and SeedAdmin via 'dotnet user-secrets set --project src/DentalClinic.API ...' if not already set." -ForegroundColor Gray
    dotnet ef database update --project $infraProject --startup-project $apiProject
}

if ($RunApi) {
    Write-Host "4. Starting DentalClinic.API..." -ForegroundColor Green
    dotnet run --project $apiProject
}
