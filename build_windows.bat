@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK was not found. Install the .NET 8 SDK first.
  exit /b 1
)
dotnet --list-sdks
dotnet restore src\LotusDesktopPet\LotusDesktopPet.csproj
if errorlevel 1 exit /b 1
dotnet publish src\LotusDesktopPet\LotusDesktopPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish\win-x64
if errorlevel 1 exit /b 1
echo.
echo Build complete: publish\win-x64\LotusDesktopPet.exe
endlocal
