param([switch]$CaptureScreenshots, [switch]$WriteRuns)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
Push-Location $projectRoot
try {
    & (Join-Path $PSScriptRoot 'build.ps1')

    # Each UniTest target saves its TRX and console log next to its own documents.
    [Console]::OutputEncoding = [Text.Encoding]::UTF8
    $env:DOTNET_CLI_UI_LANGUAGE = 'en-US'
    $env:VSLANG = '1033'
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $env:UNITRAIN_RUN_STAMP = $stamp
    if ($WriteRuns) { $env:UNITRAIN_WRITE_RUNS = '1' }
    if ($CaptureScreenshots) { $env:UNITRAIN_CAPTURE_DIRECTORY = Join-Path $projectRoot 'docs/Resources' }

    $project = 'tests/UniTrainCasual.Tests/UniTrainCasual.Tests.csproj'
    $failed = @()
    foreach ($target in 'Input', 'Train', 'Scenes') {
        $results = "tests/UniTrainCasual.Tests/UniTest/$target/docs"
        $name = "$stamp-$($target.ToLowerInvariant())-unitest"
        dotnet test $project -c Release --no-build --filter "TestCategory=$target" --results-directory $results `
            --logger "trx;LogFileName=$name.trx" --logger 'console;verbosity=normal' |
            Out-File -FilePath (Join-Path $results "$name.log") -Encoding utf8
        if ($LASTEXITCODE -ne 0) { $failed += $target }
        Get-Content (Join-Path $results "$name.log") | Select-String -Pattern '^UniTest |Total tests|Passed:|Failed:|Skipped:'
    }

    if ($failed.Count -gt 0) { throw "UniTest verification failed: $($failed -join ', ')" }
}
finally {
    Remove-Item Env:UNITRAIN_RUN_STAMP, Env:UNITRAIN_WRITE_RUNS, Env:UNITRAIN_CAPTURE_DIRECTORY, Env:DOTNET_CLI_UI_LANGUAGE, Env:VSLANG `
        -ErrorAction SilentlyContinue
    Pop-Location
}
