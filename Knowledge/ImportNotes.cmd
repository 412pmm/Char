@echo off
setlocal
chcp 65001 >nul
set "PYTHONUTF8=1"
set "PYTHON=python"
if exist "D:\Anaconda\python.exe" set "PYTHON=D:\Anaconda\python.exe"
"%PYTHON%" "%~dp0SyncNotes.py" --apply
set "RESULT=%errorlevel%"
pause
exit /b %RESULT%
