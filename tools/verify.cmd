@echo off
rem ---------------------------------------------------------------
rem One-shot verification for the GameFramework Godot port.
rem Runs every build + the offline unit tests, then (if a Godot
rem binary is passed) the runtime self test scene and a demo smoke run.
rem
rem usage: tools\verify.cmd [path\to\godot_console.exe]
rem ---------------------------------------------------------------
setlocal
cd /d "%~dp0.."

echo === [1/6] core + tests + manifest + tools (solution) ===
dotnet build GodotFramework.sln --nologo -v q || goto :fail

echo === [2/6] Godot adapter (Godot.NET.Sdk) ===
dotnet build src\GodotGameFramework --nologo -v q || goto :fail

echo === [3/6] demo project ===
dotnet build samples\GodotDemo --nologo -v q || goto :fail

echo === [4/6] offline unit tests (~21 tests) ===
dotnet run --project tests\GameFramework.Tests || goto :fail

if "%~1"=="" (
  echo === [5/6] runtime self test: skipped ^(no Godot executable passed^) ===
  echo === [6/6] headless smoke run: skipped ===
  goto :done
)

echo === [5/6] runtime self test ^(21 components / events / resource / data table / localization / entity / fsm / ui / procedures^) ===
"%~1" --headless --path samples\GodotDemo --scene res://Assets/SelfTest.tscn > "%TEMP%\gf_selftest.log" 2>&1
if errorlevel 1 (
  echo SELFTEST FAILED - see %TEMP%\gf_selftest.log
  findstr /C:"SELFTEST FAIL" "%TEMP%\gf_selftest.log"
  goto :fail
)
findstr /C:"self test done" "%TEMP%\gf_selftest.log"

echo === [6/6] demo headless smoke run ===
"%~1" --headless --path samples\GodotDemo --quit-after 200 > "%TEMP%\gf_demo.log" 2>&1
findstr /C:"Bootstrap ready" /C:"LoadAsset success" /C:"PROCEDURE Level" /C:"BAG grid refreshed" "%TEMP%\gf_demo.log" || goto :fail

:done
echo.
echo ALL CHECKS PASSED
exit /b 0

:fail
echo.
echo VERIFICATION FAILED
exit /b 1
