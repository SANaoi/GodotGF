@echo off
rem ---------------------------------------------------------------
rem One-shot verification for the GameFramework Godot port.
rem Runs every build + the test suite, and (if a Godot binary is
rem available) a headless smoke run of the demo project.
rem
rem usage: tools\verify.cmd [path\to\godot_console.exe]
rem ---------------------------------------------------------------
setlocal
cd /d "%~dp0.."

echo === [1/5] core + tests + manifest + tools (solution) ===
dotnet build GodotFramework.sln --nologo -v q || goto :fail

echo === [2/5] Godot adapter (Godot.NET.Sdk) ===
dotnet build src\GodotGameFramework --nologo -v q || goto :fail

echo === [3/5] demo project ===
dotnet build samples\GodotDemo --nologo -v q || goto :fail

echo === [4/5] tests ===
dotnet run --project tests\GameFramework.Tests || goto :fail

echo === [5/5] headless smoke run ===
if "%~1"=="" (
  echo skipped: no Godot executable passed as argument
  goto :done
)

"%~1" --headless --path samples\GodotDemo --quit-after 120 2>&1 | findstr /C:"Bootstrap ready" /C:"LoadAsset success" /C:"物品数据表" /C:"拾取事件"
if errorlevel 1 goto :fail

:done
echo.
echo ALL CHECKS PASSED
exit /b 0

:fail
echo.
echo VERIFICATION FAILED
exit /b 1
