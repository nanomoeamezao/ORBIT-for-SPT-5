param([Parameter(Mandatory)][string]$SPTPath)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..").Path
$game = (Resolve-Path -LiteralPath $SPTPath).Path
if ((Get-Item "$game\EscapeFromTarkov.exe").VersionInfo.FilePrivatePart -ne 48982 -or
    [Reflection.AssemblyName]::GetAssemblyName("$game\SPT_Runtime\SPTarkov.Server.Core.dll").Version -ne [version]'5.0.0.0') {
    throw 'Expected SPT 5.0.0 and EFT 48982'
}
$version = ([xml](Get-Content -Raw -LiteralPath "$root\Orbit.Server\Orbit.Server.csproj")).Project.PropertyGroup.Version |
    Where-Object { $_ } | Select-Object -First 1
if ($version -notmatch '^\d+\.\d+\.\d+-test\.\d+$') { throw 'Expected a test version' }
$dir = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dir | Out-Null
if ((Get-Item -LiteralPath $dir).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Unexpected output path' }
$name = "ORBIT-$version-SPT5-48982.zip"
$zip = Join-Path $dir $name
$files = [ordered]@{
    'BepInEx/plugins/ORBIT/ORBIT.dll' = "$root\Orbit\bin\Release\ORBIT.dll"
    'BepInEx/plugins/ORBIT/LICENSE.txt' = "$root\LICENSE"
    'BepInEx/plugins/ORBIT/TEST-BUILD.md' = "$root\SPT5-TEST.md"
    'SPT_Runtime/user/mods/ORBIT/Orbit.Server.dll' = "$root\Orbit.Server\bin\Release\net10.0\Orbit.Server.dll"
}
foreach ($project in 'Orbit','Orbit.Server') {
    & dotnet build "$root\$project\$project.csproj" -c Release -t:Rebuild "-p:SPTPath=$game" "-p:SPT_DIR=$game\SPT_Runtime" -p:DeployOnBuild=false
    if ($LASTEXITCODE) { throw "$project build failed" }
}
foreach ($file in $files.Values) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing input $file" }
    if ($file.EndsWith('.dll') -and !([Diagnostics.FileVersionInfo]::GetVersionInfo($file).ProductVersion -split '\+')[0].Equals($version)) {
        throw "Version mismatch in $file"
    }
}
$temp = "$zip.$([guid]::NewGuid().ToString('N')).tmp"
try {
    $out = [IO.Compression.ZipFile]::Open($temp, 'Create')
    try {
        foreach ($key in $files.Keys) {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($out, $files[$key], $key)
        }
    } finally { $out.Dispose() }
    $check = [IO.Compression.ZipFile]::OpenRead($temp)
    try {
        if ($check.Entries.Count -ne $files.Count) { throw 'Unexpected package contents' }
        foreach ($key in $files.Keys) {
            $stream = $check.GetEntry($key).Open()
            try { $hash = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
            if ($hash -ne (Get-FileHash -LiteralPath $files[$key]).Hash) { throw "Mismatch in $key" }
        }
    } finally { $check.Dispose() }
    [IO.File]::Move($temp, $zip, $true)
    "$((Get-FileHash -LiteralPath $zip).Hash)  $name" | Set-Content -LiteralPath "$zip.sha256" -Encoding ascii
    Get-Content -LiteralPath "$zip.sha256"
} finally {
    if (Test-Path -LiteralPath $temp) { Remove-Item -LiteralPath $temp }
}
