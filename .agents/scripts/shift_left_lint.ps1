param(
    [switch]$Hook
)

$ErrorActionPreference = 'Stop'

function Test-CSharpContent {
    param(
        [string]$NormalizedPath,
        [string]$Text,
        [bool]$CheckLineCount
    )

    $violations = New-Object System.Collections.Generic.List[string]
    if ([string]::IsNullOrEmpty($Text)) { return $violations }

    $lines = $Text -split "`r?`n"
    if ($CheckLineCount -and $lines.Count -gt 200) {
        $violations.Add("${NormalizedPath}:1: [MAX_LINES_200] File has $($lines.Count) lines (limit 200).")
    }

    $isCore = $NormalizedPath -match '(^|/)Assets/_Project/Scripts/Core/'
    $isUi = $NormalizedPath -match '(^|/)Assets/_Project/Scripts/UI/'
    $isRuntimeScript = $NormalizedPath -match '(^|/)Assets/_Project/Scripts/'

    for ($i = 0; $i -lt $lines.Count; $i++) {
        $lineNum = $i + 1
        $line = $lines[$i]

        if ($line -match '^\s*///') {
            $violations.Add("${NormalizedPath}:${lineNum}: [NO_XML_DOC] Remove XML doc comment.")
        }
        elseif ($line -match '^\s*/\*') {
            $violations.Add("${NormalizedPath}:${lineNum}: [NO_BLOCK_COMMENT] Remove block comment.")
        }
        elseif ($line -match '^\s*//' -and $line -notmatch '^\s*//\s*WHY:\s*\S') {
            $violations.Add("${NormalizedPath}:${lineNum}: [NO_INLINE_COMMENT] Remove comment or use '// WHY: <reason>'.")
        }

        if ($line -match '^\s*namespace\s+[\w\.]+\s*;' -or $line -match '^\s*global\s+using\s+' -or $line -match '\brecord\s+struct\b') {
            $violations.Add("${NormalizedPath}:${lineNum}: [CSHARP_9_ONLY] C# 10+ syntax is forbidden.")
        }

        if ($isCore -and $line -match '^\s*using\s+(UnityEngine|UnityEditor)\b') {
            $violations.Add("${NormalizedPath}:${lineNum}: [CORE_NO_UNITY] EvoSummon.Core must not reference UnityEngine/UnityEditor.")
        }

        if ($isUi -and $line -match 'EvoSummon\.Presentation') {
            $violations.Add("${NormalizedPath}:${lineNum}: [UI_NO_PRESENTATION] EvoSummon.UI must not reference EvoSummon.Presentation.")
        }

        if ($isRuntimeScript -and ($line -match '^\s*using\s+System\.Linq\b' -or $line -match '\bFindObjectOfType\b')) {
            $violations.Add("${NormalizedPath}:${lineNum}: [NO_LINQ_OR_FIND] Avoid System.Linq and FindObjectOfType in runtime scripts.")
        }
    }

    return $violations
}

if ($Hook) {
    $rawInput = [Console]::In.ReadToEnd()
    if ([string]::IsNullOrWhiteSpace($rawInput)) {
        Write-Output '{"decision":"allow"}'
        exit 0
    }

    $payload = $rawInput | ConvertFrom-Json
    $toolName = $payload.toolCall.name
    $args = $payload.toolCall.args
    $targetPath = if ($args.Path) { ($args.Path -replace '\\', '/') } else { '' }

    if ($targetPath -notmatch 'Assets/_Project/.*\.cs$') {
        Write-Output '{"decision":"allow"}'
        exit 0
    }

    $textToCheck = if ($toolName -eq 'write_file') { $args.Content } else { $args.Replacement }
    $checkMaxLines = ($toolName -eq 'write_file')
    $found = Test-CSharpContent -NormalizedPath $targetPath -Text $textToCheck -CheckLineCount $checkMaxLines

    if ($found.Count -gt 0) {
        $reason = "Shift-Left Linter blocked $toolName on ${targetPath}: " + (($found | Select-Object -First 5) -join ' | ')
        $out = @{ decision = 'deny'; reason = $reason } | ConvertTo-Json -Compress
        Write-Output $out
        exit 0
    }

    Write-Output '{"decision":"allow"}'
    exit 0
}

$allViolations = New-Object System.Collections.Generic.List[string]
$roots = @('Assets/_Project/Scripts', 'Assets/_Project/Tests')
foreach ($root in $roots) {
    if (-not (Test-Path $root)) { continue }
    $files = Get-ChildItem -Path $root -Recurse -File -Filter '*.cs'
    foreach ($file in $files) {
        $rel = ($file.FullName -replace '\\', '/')
        if ($rel -match '(Assets/_Project/.*)$') { $rel = $Matches[1] }
        $content = Get-Content -Path $file.FullName -Raw
        $fileViolations = Test-CSharpContent -NormalizedPath $rel -Text $content -CheckLineCount $true
        foreach ($v in $fileViolations) { $allViolations.Add($v) }
    }
}

foreach ($v in $allViolations) { Write-Output $v }
Write-Output "TOTAL_VIOLATIONS=$($allViolations.Count)"
if ($allViolations.Count -gt 0) { exit 1 }
exit 0
