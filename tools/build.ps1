param([switch]$Publish)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    dotnet build 'UniTrainCasual.sln' -c Release --nologo -m:1 -nr:false
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    if ($Publish) {
        # Publish to a temporary folder first so a failed publish keeps the previous distribution.
        $staging = Join-Path $projectRoot 'tmp/publish'
        if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
        dotnet publish 'src/UniTrainCasual.WinForms/UniTrainCasual.WinForms.csproj' -c Release -r win-x64 --self-contained true -o $staging --nologo -m:1 -nr:false
        if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
        $output = Join-Path $projectRoot 'dist'
        if (Test-Path $output) { Remove-Item $output -Recurse -Force }
        Move-Item $staging $output
        Remove-Item (Join-Path $projectRoot 'tmp') -Recurse -Force -ErrorAction SilentlyContinue
    }
}
finally { Pop-Location }
