@echo off
setlocal
title 1T Jatetxea - IT Kontrol Zentrala (.NET 10)
color 0b

set "SERVER_DIR=%~dp0server\Jatetxea.AdminZentrala"
set "CSPROJ=%SERVER_DIR%\Jatetxea.AdminZentrala.csproj"
set "RELEASE_DLL=%SERVER_DIR%\bin\Release\net10.0\Jatetxea.AdminZentrala.dll"
set "DEBUG_DLL=%SERVER_DIR%\bin\Debug\net10.0\Jatetxea.AdminZentrala.dll"

if "%ADMIN_IT_BIND_HOST%"=="" set "ADMIN_IT_BIND_HOST=127.0.0.1"

echo Oharra: Rust mahaigaineko aplikazioa (:5001) da bitar ofiziala.
echo .NET 10 web zerbitzaria abiarazten: http://%ADMIN_IT_BIND_HOST%:5000

where dotnet >nul 2>&1
if errorlevel 1 (
    echo Errorea: Ez da dotnet CLI aurkitu PATH-ean. Instalatu .NET 10 SDK.
    pause
    exit /b 1
)

if exist "%RELEASE_DLL%" (
    pushd "%SERVER_DIR%"
    dotnet "%RELEASE_DLL%"
    set "EXIT_CODE=%ERRORLEVEL%"
    popd
    exit /b %EXIT_CODE%
)

if exist "%DEBUG_DLL%" (
    pushd "%SERVER_DIR%"
    dotnet "%DEBUG_DLL%"
    set "EXIT_CODE=%ERRORLEVEL%"
    popd
    exit /b %EXIT_CODE%
)

if not exist "%CSPROJ%" (
    echo Errorea: Ez da proiektua aurkitu: "%CSPROJ%"
    pause
    exit /b 1
)

pushd "%SERVER_DIR%"
dotnet run --project "%CSPROJ%"
set "EXIT_CODE=%ERRORLEVEL%"
popd
exit /b %EXIT_CODE%
