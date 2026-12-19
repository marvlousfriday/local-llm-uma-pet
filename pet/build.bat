@echo off
setlocal
cd /d "%~dp0src43" || exit /b 1
if not exist "Desktop_Gremlin\ChatWindow.xaml" (
    echo Run pet\prepare.ps1 on Desktop_Gremlin v4.3 first.
    exit /b 1
)
set "MSB=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
if not exist "%MSB%" set "MSB=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\MSBuild.exe"
if not exist "%MSB%" (
    echo MSBuild not found. Install .NET Framework 4.8.
    exit /b 1
)
set "ROSLYN=%~dp0tools\roslyn\tools"
if not exist "%ROSLYN%\csc.exe" (
    echo Extract Microsoft.Net.Compilers 3.11.0 to pet\tools\roslyn.
    exit /b 1
)
set "REFS=%~dp0tools\net48\build"
if exist "%REFS%\.NETFramework\v4.8\PresentationFramework.dll" (
    set "FrameworkPathOverride=%REFS%\.NETFramework\v4.8"
    set "TargetFrameworkRootPath=%REFS%"
) else if not exist "%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\PresentationFramework.dll" (
    echo Install the .NET Framework 4.8 Developer Pack or extract Microsoft.NETFramework.ReferenceAssemblies.net48 1.0.3 to pet\tools\net48.
    exit /b 1
)
"%MSB%" Desktop_Gremlin\Desktop_Gremlin.csproj /p:Configuration=Release "/p:CscToolPath=%ROSLYN%" /p:CscToolExe=csc.exe /v:minimal /nologo
if errorlevel 1 exit /b 1
if not exist "Desktop_Gremlin\bin\Release\DesktopGremlin.exe" exit /b 1
echo Built Desktop_Gremlin\bin\Release\DesktopGremlin.exe
exit /b 0
