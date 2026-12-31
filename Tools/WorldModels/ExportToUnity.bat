@echo off
rem Double-click this file to send all models of the world from Blender to Unity.
rem To send only one file, drag its .blend file onto this file.
rem After that choose in Unity: UAV Simulator > World > Bake Blocks.
setlocal
cd /d "%~dp0"

rem Uses the newest Blender in Program Files. To use another one, write its path here:
set "BLENDER="
if not defined BLENDER for /d %%D in ("%ProgramFiles%\Blender Foundation\Blender *") do if exist "%%D\blender.exe" set "BLENDER=%%D\blender.exe"
if not defined BLENDER (
    echo Blender was not found. Write its path in this file, after "set BLENDER=".
    pause
    exit /b 1
)

set FAILED=0
if "%~1"=="" (
    for %%F in (*.blend) do call :export "%%F"
) else (
    call :export "%~1"
)
echo.
if %FAILED%==0 (echo Finished. Go back to Unity and choose UAV Simulator, World, Bake Blocks.) else (echo Something went wrong. Read the messages above.)
pause
exit /b %FAILED%

:export
rem Blender writes into a file first, because lines get lost when its text goes straight to findstr.
set "REPORT=%~dp0ExportToUnity.log"
"%BLENDER%" -b "%~1" --python-exit-code 1 --python "%~dp0export_fbx.py" > "%REPORT%" 2>&1
if errorlevel 1 set FAILED=1
findstr /r /c:"^EXPORTED" /c:"^  " /c:"Error" /c:"ERROR" /c:"^Traceback" "%REPORT%"
if errorlevel 1 set FAILED=1
del "%REPORT%"
exit /b
