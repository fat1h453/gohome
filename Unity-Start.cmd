@echo off
setlocal
cd /d "%~dp0"
if exist "Game-Build\Fernlicht.exe" if exist "Game-Build\UnityPlayer.dll" if exist "Game-Build\Fernlicht_Data\globalgamemanagers" goto play
call "%~dp0Unity-Windows-Build.cmd"
if errorlevel 1 exit /b 1
:play
start "" "%~dp0Game-Build\Fernlicht.exe" %*
