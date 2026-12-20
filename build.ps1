param(
    [string]$GameDirectory = ''
)
$ErrorActionPreference = 'Stop'
$projectRoot = $PSScriptRoot

dotnet build (Join-Path $projectRoot 'Source\JustHelpMeMilira.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Mod compilation failed.' }

dotnet run --project (Join-Path $projectRoot 'Tests\Tests.csproj') -c Release
if ($LASTEXITCODE -ne 0) { throw 'Budget allocation checks failed.' }

if ($GameDirectory) {
    dotnet run --project (Join-Path $projectRoot 'Checks\GameChecks.csproj') -c Release -- $GameDirectory
    if ($LASTEXITCODE -ne 0) { throw 'Game API and Harmony checks failed.' }
}

$packageRoot = Join-Path $projectRoot '.dist\staging\JustHelpMeMilira'
foreach ($relative in @('About', 'Assemblies', 'Languages')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $packageRoot $relative) | Out-Null
}
Copy-Item -LiteralPath (Join-Path $projectRoot 'About\About.xml') -Destination (Join-Path $packageRoot 'About') -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'Assemblies\JustHelpMeMilira.dll') -Destination (Join-Path $packageRoot 'Assemblies') -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'Languages\ChineseSimplified'),(Join-Path $projectRoot 'Languages\English') -Destination (Join-Path $packageRoot 'Languages') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $projectRoot 'README.md') -Destination $packageRoot -Force
$archive = Join-Path $projectRoot '.dist\JustHelpMeMilira-1.7.zip'
Compress-Archive -LiteralPath $packageRoot -DestinationPath $archive -Force
Write-Output "Package: $archive"
