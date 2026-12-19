$ErrorActionPreference = 'Stop'
$root = Join-Path $PSScriptRoot '..\native\packages'
New-Item -ItemType Directory -Force $root | Out-Null
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach ($package in (Get-Content "$PSScriptRoot\dependencies.json" -Raw | ConvertFrom-Json)) {
    $id = $package.id
    $version = $package.version
    $zip = Join-Path $root ($package.name + '.zip')
    if (!(Test-Path -LiteralPath $zip)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$id/$version/$id.$version.nupkg" -OutFile $zip -UseBasicParsing
    }
    if ((Get-FileHash $zip).Hash -ne $package.hash) { throw "Unexpected package checksum for $id" }
    if ($package.name -eq 'win') {
        $archive = [IO.Compression.ZipFile]::OpenRead($zip)
        try {
            $entry = $archive.GetEntry('c/UnionMetadata/10.0.22621.0/Windows.winmd')
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry, (Join-Path $root 'Windows.winmd'), $true)
        } finally { $archive.Dispose() }
    } else {
        Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $root $id) -Force
    }
}
