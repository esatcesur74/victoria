param([switch]$Refresh)
$ErrorActionPreference = 'Stop'
function Read-RepositoryGit {
    $result = & git -C "$PSScriptRoot/.." @args
    if ($LASTEXITCODE -ne 0) { throw "Git failed: $args" }
    $result
}
$base = 'origin/balance/fixes-v1'
$lanes = 'economy','politics'
if ($Refresh) {
    Read-RepositoryGit fetch --no-tags origin 'refs/heads/balance/fixes-v1:refs/remotes/origin/balance/fixes-v1' 'refs/heads/feature/economy:refs/remotes/origin/feature/economy' 'refs/heads/feature/politics:refs/remotes/origin/feature/politics'
} else { Write-Output 'Offline view of last fetched refs' }
Read-RepositoryGit status -sb
Read-RepositoryGit worktree list
Read-RepositoryGit log -1 --oneline $base
Read-RepositoryGit show "${base}:docs/TASKS.md"
$changed = @{}
foreach ($lane in $lanes) {
    $ref = "origin/feature/$lane"
    Write-Output "=== $ref ==="
    Read-RepositoryGit log -1 --oneline $ref
    Read-RepositoryGit show "${ref}:docs/handoff/$lane.md"
    $changed[$lane] = @(Read-RepositoryGit diff --name-only "$base...$ref")
    $changed[$lane]
}
$shared = @($changed.economy | Where-Object { $_ -in $changed.politics })
if ($shared.Count) { Write-Warning "Review overlapping paths: $($shared -join ', ')" }
else { Write-Output 'No overlapping published paths' }
