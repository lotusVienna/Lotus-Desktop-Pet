@echo off
setlocal
cd /d "%~dp0"

where dotnet >nul 2>nul
if errorlevel 1 (
  echo .NET 8 SDK was not found. Install the .NET 8 SDK first.
  exit /b 1
)

set "PROJECT_FILE="
for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$p = Get-ChildItem -Path . -Filter LotusDesktopPet.csproj -File -Recurse | Where-Object { $_.FullName -notmatch '[\\/](bin|obj|publish)[\\/]' }; if ($p.Count -eq 1) { $p[0].FullName } else { exit 1 }"`) do set "PROJECT_FILE=%%P"

if not defined PROJECT_FILE (
  echo Could not uniquely locate LotusDesktopPet.csproj under:
  echo %CD%
  exit /b 1
)

echo Using project: "%PROJECT_FILE%"
dotnet restore "%PROJECT_FILE%"
if errorlevel 1 exit /b 1

dotnet publish "%PROJECT_FILE%" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o publish\win-x64
if errorlevel 1 exit /b 1

echo.
echo Build complete: publish\win-x64\LotusDesktopPet.exe
endlocal
