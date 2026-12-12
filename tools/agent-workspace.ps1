# 创建 / 回收子代理工作区
#
# 子代理在同仓库的独立副本里工作（避免并行构建互相踩 obj/ 与半成品文件），
# 完成后用 -Merge 把指定模块目录搬回主工作区。
#
# 用法：
#   ./tools/agent-workspace.ps1 -Name wave1a -Create
#   ./tools/agent-workspace.ps1 -Name wave1a -Merge Fsm,Procedure,DataNode
[CmdletBinding(DefaultParameterSetName = 'Create')]
param(
    [Parameter(Mandatory = $true)]
    [string]$Name,

    [Parameter(ParameterSetName = 'Create')]
    [switch]$Create,

    [Parameter(ParameterSetName = 'Merge', Mandatory = $true)]
    [string[]]$Merge
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$workRoot = Join-Path $root 'work'
$target = Join-Path $workRoot $Name

if ($Create) {
    if (Test-Path $target) {
        Write-Host "workspace already exists: $target"
        exit 0
    }

    New-Item -ItemType Directory -Force -Path $workRoot | Out-Null
    New-Item -ItemType Directory -Force -Path $target | Out-Null

    foreach ($item in @('src', 'tests', 'docs', 'GodotFramework.sln', 'Directory.Build.props', 'NuGet.config', 'README.md')) {
        Copy-Item -Recurse -Force (Join-Path $root $item) (Join-Path $target $item)
    }

    # 离线 NuGet 源（GodotSharp 等）必须在副本里可见
    New-Item -ItemType Directory -Force -Path (Join-Path $target 'packages') | Out-Null
    Copy-Item -Force (Join-Path $root 'packages\*.nupkg') (Join-Path $target 'packages')

    Write-Host "created $target"
    exit 0
}

foreach ($module in $Merge) {
    $source = Join-Path $target "src\GodotGameFramework\$module"
    $destination = Join-Path $root "src\GodotGameFramework\$module"

    if (-not (Test-Path $source)) {
        Write-Host "skip missing module: $module"
        continue
    }

    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Copy-Item -Recurse -Force (Join-Path $source '*') $destination
    Write-Host "merged $module"
}
