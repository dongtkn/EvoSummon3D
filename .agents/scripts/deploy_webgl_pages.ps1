param(
    [string]$BuildDir = "Builds/WebGL",
    [string]$Branch = "gh-pages"
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path (Join-Path $BuildDir "index.html"))) {
    Write-Error "Missing '$BuildDir/index.html'. Rebuild WebGL in Unity Editor first."
    exit 1
}

$worktreeDir = Join-Path $env:TEMP ("evosummon-gh-pages-" + [Guid]::NewGuid().ToString("N").Substring(0, 8))

try {
    git fetch origin $Branch 2>$null | Out-Null
    $remoteExists = $LASTEXITCODE -eq 0

    if ($remoteExists) {
        git worktree add -B $Branch $worktreeDir "origin/$Branch"
    }
    else {
        git worktree add --orphan -b $Branch $worktreeDir
    }

    Get-ChildItem -Path $worktreeDir -Force | Where-Object { $_.Name -ne ".git" } | Remove-Item -Recurse -Force
    Copy-Item -Path (Join-Path $BuildDir "*") -Destination $worktreeDir -Recurse -Force
    New-Item -Path (Join-Path $worktreeDir ".nojekyll") -ItemType File -Force | Out-Null

    Push-Location $worktreeDir
    git add -A
    $status = git status --porcelain
    if ([string]::IsNullOrWhiteSpace($status)) {
        Write-Output "No WebGL changes to deploy."
    }
    else {
        git commit -m "deploy(webgl): publish EvoSummon3D vertical slice"
        git push -u origin $Branch
    }
    Pop-Location
}
finally {
    if (Test-Path $worktreeDir) {
        git worktree remove --force $worktreeDir 2>$null | Out-Null
    }
}
