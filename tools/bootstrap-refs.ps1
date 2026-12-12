# Fetch the upstream reference repositories used for analysis.
# They are git-ignored: the port must never depend on them at build time.
[CmdletBinding()]
param(
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

New-Item -ItemType Directory -Force -Path ref | Out-Null

$repos = @(
    @{ Name = 'GameFramework'; Url = 'https://github.com/EllanJiang/GameFramework.git' },
    @{ Name = 'UnityGameFramework'; Url = 'https://github.com/EllanJiang/UnityGameFramework.git' },
    @{ Name = 'RE_BA'; Url = 'https://github.com/SANaoi/RE_BA.git' }
)

foreach ($repo in $repos) {
    $target = Join-Path 'ref' $repo.Name
    if ((Test-Path (Join-Path $target '.git')) -and -not $Force) {
        Write-Host "skip $($repo.Name) (already cloned)"
        continue
    }

    if (Test-Path $target) {
        Remove-Item -Recurse -Force $target
    }

    Write-Host "clone $($repo.Url)"
    git clone --depth 1 $repo.Url $target
}

Write-Host 'reference repositories ready'
