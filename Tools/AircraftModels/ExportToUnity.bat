@echo off
rem Double-click this file to send all aircraft models from Blender to Unity.
rem To send only one, drag its .blend file onto this file.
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
if %FAILED%==0 (echo Finished. Go back to Unity; it loads the new models by itself.) else (echo Something went wrong. Read the messages above.)
pause
exit /b %FAILED%

:export
"%BLENDER%" -b "%~1" --python-exit-code 1 --python "%~dp0export_fbx.py" 2>&1 | findstr /b /c:"EXPORTED" /c:"  " /c:"ERROR" /c:"Error" /c:"Traceback"
if not exist "%~dp0..\..\Assets\Models\Aircraft\%~n1.fbx" set FAILED=1
exit /b
