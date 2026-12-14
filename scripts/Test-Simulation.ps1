param([string]$Filter)
$ErrorActionPreference = 'Stop'
$tree = git -C "$PSScriptRoot/.." worktree list --porcelain | Select-Object -First 1
if ($tree -notlike 'worktree *') { throw 'Cannot locate primary worktree' }
$portable = Join-Path $tree.Substring(9) '.tools/dotnet/dotnet.exe'
$dotnet = if (Test-Path -LiteralPath $portable) { $portable } else { (Get-Command dotnet).Source }
$arguments = @('test','src/Sim.Tests','-c','Release','-m:1')
if ($Filter) { $arguments += @('--filter',$Filter) }
Push-Location "$PSScriptRoot/.."
try {
    & $dotnet @arguments
    if ($LASTEXITCODE -ne 0) { throw "Tests failed ($LASTEXITCODE)" }
} finally { Pop-Location }
