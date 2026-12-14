# Links each local package's Samples~ entries into Assets/Samples with directory junctions,
# so the development project edits the package samples directly (single copy, stable GUIDs).
# Remove a link with `cmd /c rmdir <path>`; never delete it from Unity or with Remove-Item -Recurse.

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Get-ChildItem (Join-Path $root 'Packages') -Directory | ForEach-Object {
    $manifestPath = Join-Path $_.FullName 'package.json'
    if (-not (Test-Path $manifestPath)) { return }
    $manifest = Get-Content $manifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
    if (-not $manifest.samples) { return }

    foreach ($sample in $manifest.samples) {
        $target = Join-Path $_.FullName ($sample.path -replace '/', '\')
        $link = Join-Path $root "Assets\Samples\$($manifest.displayName)\$($sample.displayName)"

        if (-not (Test-Path $target)) {
            Write-Warning "Missing sample source: $target"
            continue
        }

        if (Test-Path $link) {
            $item = Get-Item $link -Force
            if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) {
                Write-Host "Linked:  $link"
            }
            else {
                Write-Warning "Skipped, a real folder already exists: $link"
            }
            continue
        }

        New-Item -ItemType Directory -Path (Split-Path $link) -Force | Out-Null
        New-Item -ItemType Junction -Path $link -Target $target | Out-Null
        Write-Host "Created: $link -> $target"
    }
}
