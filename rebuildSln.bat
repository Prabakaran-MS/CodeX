@echo off
setlocal
pushd "%~dp0"

set "SOLUTION=CodeX.slnx"
set "CONFIGURATION=Debug"

echo.
echo ==========================================
echo          CodeX - BUILD PIPELINE
echo ==========================================

echo.
echo [1/4] Projects in %SOLUTION%:
powershell -NoProfile -ExecutionPolicy Bypass -Command "$ErrorActionPreference = 'Stop'; try { [xml]$solution = Get-Content -LiteralPath '%SOLUTION%' -Raw; $projects = $solution.SelectNodes('//Project[@Path]'); if ($projects.Count -eq 0) { throw 'No project entries were found.' }; foreach ($project in $projects) { Write-Host ('  ' + $project.GetAttribute('Path')) -ForegroundColor Magenta } } catch { Write-Error $_; exit 1 }"
if errorlevel 1 goto error

echo.
echo [2/4] Cleaning Solution...
dotnet clean "%SOLUTION%" -c %CONFIGURATION%
if errorlevel 1 goto error

echo.
echo [3/4] Restoring NuGet Packages...
dotnet restore "%SOLUTION%"
if errorlevel 1 goto error

echo.
echo [4/4] Building Solution...
dotnet build "%SOLUTION%" -c %CONFIGURATION% --no-restore
if errorlevel 1 goto error

echo.
echo BUILD COMPLETED SUCCESSFULLY
popd
exit /b 0

:error
echo BUILD FAILED
popd
exit /b 1
