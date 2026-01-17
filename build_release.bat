@echo off
echo ==========================================
echo Building MasterMinesweeper Release V1.1.0
echo ==========================================

echo.
echo [0/3] Cleaning previous builds...
if exist "publish" rd /s /q "publish"
if exist "publish-small" rd /s /q "publish-small"
dotnet clean MasterMinesweeper.csproj -c Release -v m

echo.
echo [1/3] Building Full Version (Self-Contained, Trimmed, Compressed)...
echo ----------------------------------------------------------------
:: -p:_SuppressWpfTrimError=true forces trimming even heavily on WPF (Use with caution, but required for size)
echo Executing dotnet publish for Full Version...
dotnet publish MasterMinesweeper.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o publish

echo.
echo [2/3] Building Slim Version (Framework-Dependent)...
echo ----------------------------------------------------------------
echo Executing dotnet publish for Slim Version...
dotnet publish MasterMinesweeper.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=None -o publish-small

echo.
echo [3/3] Finalizing artifacts...
echo ----------------------------------------------------------------
if exist "publish-small\MasterMinesweeper.exe" (
    move /Y "publish-small\MasterMinesweeper.exe" "publish-small\MasterMinesweeper-Slim.exe"
    echo Renamed publish-small\MasterMinesweeper.exe to MasterMinesweeper-Slim.exe
)

echo.
echo ==========================================
echo Build Complete!
echo ==========================================
