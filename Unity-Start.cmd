@echo off
setlocal
cd /d "%~dp0"
if exist "Game-Build\Fernlicht.exe" if exist "Game-Build\Fernlicht_Data\globalgamemanagers" goto play
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "EDITOR=%UNITY_EDITOR%"
if not exist "%EDITOR%" goto missing
echo Building Fernlicht for Windows. This may take a few minutes.
echo Please close the project in Unity before building.
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%~dp0Unity" -buildTarget Win64 -executeMethod FernBuild.Windows -logFile "%~dp0Unity-Build.log"
if errorlevel 1 goto failed
if not exist "Game-Build\Fernlicht.exe" goto failed
:play
start "" "%~dp0Game-Build\Fernlicht.exe"
exit /b 0
:missing
echo Unity 6000.3.10f1 was not found in the default Hub directory.
echo See README.txt for custom editor paths.
echo Open Fernlicht.html to play immediately.
pause
exit /b 1
:failed
echo Build failed. Check Unity-Build.log.
echo Open Fernlicht.html to play immediately.
pause
exit /b 1
