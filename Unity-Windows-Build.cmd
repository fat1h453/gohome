@echo off
setlocal
cd /d "%~dp0"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "EDITOR=%UNITY_EDITOR%"
if not exist "%EDITOR%" goto missing
echo Building Fernlicht for Windows. This may take a few minutes.
echo Please close the project in Unity before building.
start "" /wait "%EDITOR%" -batchmode -nographics -quit -projectPath "%~dp0Unity" -buildTarget Win64 -executeMethod FernBuild.Windows -logFile "%~dp0Unity-Build.log"
if errorlevel 1 goto failed
if not exist "Game-Build\Fernlicht.exe" goto failed
if not exist "Game-Build\Fernlicht_Data\globalgamemanagers" goto failed
if not exist "Game-Build\UnityPlayer.dll" goto failed
echo Build complete. Game-Build\Fernlicht.exe
exit /b 0
:missing
echo Unity 6000.3.10f1 with Windows Build Support is required.
echo For a custom path set UNITY_EDITOR to the full path of Unity.exe.
pause
exit /b 1
:failed
echo Windows build failed. See Unity-Build.log.
pause
exit /b 1
