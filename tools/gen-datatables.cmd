@echo off
rem ---------------------------------------------------------------
rem Batch-generate DataTables for samples\GodotDemo:
rem   *.bytes -> samples\GodotDemo\GameMain\DataTables
rem   DR*.cs  -> samples\GodotDemo\GameMain\Scripts\DataTable
rem   *Id.cs  -> samples\GodotDemo\GameMain\Scripts\DataTable
rem ---------------------------------------------------------------
setlocal
cd /d "%~dp0.."

dotnet run --project tools\DataTableGenerator -- ^
    samples\GodotDemo\GameMain\DataTables ^
    samples\GodotDemo\GameMain\DataTables ^
    GodotDemo.GameMain ^
    --code-dir samples\GodotDemo\GameMain\Scripts\DataTable ^
    --bytes-dir samples\GodotDemo\GameMain\DataTables ^
    --enum
