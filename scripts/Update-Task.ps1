#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^(ECO|POL|INT|QA|EXT)-[0-9]{2}$')][string]$Task,
    [Parameter(Mandatory)][ValidateSet('Açık','Sürüyor','Kısmi','Bekliyor','Dalda','Bitti','Koşullu')][string]$Status,
    [Parameter(Mandatory)][ValidateLength(3,240)][string]$Note,
    [switch]$Preview
)
$ErrorActionPreference = 'Stop'
$Task = $Task.ToUpperInvariant()
if ($Note -match '[|\r\n]' -or !$Note.Trim()) { throw 'Tek satırlık kısa bir sonuç yazın.' }
$root = Split-Path $PSScriptRoot
function Read-BoardGit {
    $encoding = [Console]::OutputEncoding
    try {
        [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
        $result = & git -C $root @args
        if ($LASTEXITCODE) { throw "Git işlemi başarısız: $args" }
        $result
    } finally {
        [Console]::OutputEncoding = $encoding
    }
}
$base = 'balance/fixes-v1'
$path = 'docs/TASKS.md'
$branch = Read-BoardGit branch --show-current
$owner = switch ($Task.Split('-')[0]) {
    'POL' { 'feature/politics' }
    'ECO' { 'feature/economy' }
    default { $base }
}
if ($branch -ne $owner -and $branch -ne $base) { throw "Bu görevin dalı $owner" }
if ($branch -ne $base -and $Status -eq 'Bitti') { throw 'Özellik dalında Dalda kullanın.' }
if ($env:GIT_INDEX_FILE) { throw 'Özel Git indeksi etkinken çalıştırmayın.' }
if (Read-BoardGit status --porcelain -- $path) { throw 'Yerel panoda kaydedilmemiş değişiklik var.' }
$head = Read-BoardGit rev-parse HEAD
$previous = $null
for ($attempt = 1; $attempt -le 3; $attempt++) {
    $refs = @("refs/heads/${base}:refs/remotes/origin/$base")
    if ($branch -ne $base) { $refs += "refs/heads/${branch}:refs/remotes/origin/$branch" }
    Read-BoardGit fetch --no-tags origin @refs
    $parent = Read-BoardGit rev-parse "origin/$base"
    Read-BoardGit merge-base --is-ancestor $head "origin/$branch"
    $lines = @(Read-BoardGit show "${parent}:$path")
    $matchesForTask = @($lines | Where-Object { $_.StartsWith("| $Task |") })
    if ($matchesForTask.Count -ne 1) { throw "Benzersiz görev bulunamadı: $Task" }
    $old = $matchesForTask[0]
    if ($previous -and $old -ne $previous) { throw 'Aynı görev eşzamanlı değişti. Önce panoyu inceleyin.' }
    $previous = $old
    $parts = $old.Split('|')
    if ($parts.Count -ne 8) { throw 'Pano biçimi değişti.' }
    if ($parts[2].Trim() -eq 'Bitti' -and $branch -ne $base) { throw 'Kapanmış görevi ortak dal yöneticisi açabilir.' }
    $evidence = $head.Substring(0, 12)
    $parts[2] = " $Status "
    $parts[5] = " $evidence "
    $parts[6] = " $($Note.Trim()) "
    $new = $parts -join '|'
    Write-Output $new
    if ($Preview -or $new -ceq $old) { return }
    $identity = Read-BoardGit log -1 '--format=%an <%ae>' $parent
    if (!$identity.StartsWith('esatcesur74 <') -or
        !(Read-BoardGit var GIT_AUTHOR_IDENT).StartsWith($identity) -or
        !(Read-BoardGit var GIT_COMMITTER_IDENT).StartsWith($identity)) { throw 'Git kimliğini doğrulayın.' }

    # A private index keeps unrelated working files and staged changes out of the board commit.
    $tmp = New-TemporaryFile
    $index = "$($tmp.FullName).index"
    try {
        $lines[[array]::IndexOf($lines, $old)] = $new
        [IO.File]::WriteAllText($tmp.FullName, ($lines -join "`n") + "`n", [Text.UTF8Encoding]::new($false))
        $blob = Read-BoardGit hash-object -w -- $tmp.FullName
        $env:GIT_INDEX_FILE = $index
        Read-BoardGit read-tree $parent
        Read-BoardGit update-index --add --cacheinfo "100644,$blob,$path"
        Read-BoardGit diff --cached --check $parent
        $tree = Read-BoardGit write-tree
        if ((Read-BoardGit diff --numstat $parent $tree) -ne "1`t1`t$path") { throw 'Tek satır dışında değişiklik saptandı.' }
        if ((@(Read-BoardGit diff --name-only $parent $tree) -join ',') -ne $path) { throw 'Beklenmeyen dosya değişikliği.' }
        $commit = Read-BoardGit commit-tree $tree -p $parent -m "Update $Task progress at $evidence"
    } finally {
        Remove-Item Env:GIT_INDEX_FILE -ErrorAction SilentlyContinue
        Remove-Item -LiteralPath $tmp.FullName
        if (Test-Path -LiteralPath $index) { Remove-Item -LiteralPath $index }
    }
    & git -C $root push origin "${commit}:refs/heads/$base"
    if (!$LASTEXITCODE) {
        Write-Output "Pano gönderildi $commit"
        if ($branch -eq $base -and (Read-BoardGit rev-parse HEAD) -eq $head) {
            Read-BoardGit merge --ff-only $commit
        }
        return
    }
    Read-BoardGit fetch --no-tags origin $refs[0]
    if ((Read-BoardGit rev-parse "origin/$base") -eq $parent) { throw 'Gönderim reddedildi.' }
}
throw 'Pano yoğun biçimde değişiyor. Yenileyin ve tekrar deneyin.'
