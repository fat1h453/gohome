@echo off
setlocal
cd /d "%~dp0"
set "EDITOR=%ProgramFiles%\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe"
if defined UNITY_EDITOR set "EDITOR=%UNITY_EDITOR%"
if not exist "%EDITOR%" goto missing
echo Building Fernlicht for Android. Close the project in Unity first.
start "" /wait "%EDITOR%" -batchmode -quit -projectPath "%~dp0Unity" -buildTarget Android -executeMethod FernBuild.AndroidApk -logFile "%~dp0Unity-Android-Build.log"
if errorlevel 1 goto failed
if not exist "Android-Game-Build\Fernlicht.apk" goto failed
echo APK created at Android-Game-Build\Fernlicht.apk
exit /b 0
:missing
echo Unity 6000.3.10f1 was not found. Set UNITY_EDITOR to Unity.exe.
pause
exit /b 1
:failed
echo Build failed. Check Unity-Android-Build.log.
pause
exit /b 1
