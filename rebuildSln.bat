@echo off
setlocal

set "SOLUTION=CodeX.slnx"
set "CONFIGURATION=Debug"

echo.
echo ==========================================
echo          CodeX - BUILD PIPELINE
echo ==========================================

echo.
echo [1/3] Cleaning Solution...
dotnet clean "%SOLUTION%" -c %CONFIGURATION%
if errorlevel 1 goto error

echo.
echo [2/3] Restoring NuGet Packages...
dotnet restore "%SOLUTION%"
if errorlevel 1 goto error

echo.
echo [3/3] Building Solution...
dotnet build "%SOLUTION%" -c %CONFIGURATION% --no-restore
if errorlevel 1 goto error

echo.
echo BUILD COMPLETED SUCCESSFULLY
exit /b 0

:error
echo BUILD FAILED
exit /b 1
