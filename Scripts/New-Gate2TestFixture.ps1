param(
    [ValidateRange(5, 120)]
    [int]$LeadMinutes = 15,

    [string]$RunId = (Get-Date -Format "yyyyMMdd-HHmmss")
)

$workspaceRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$outputDirectory = Join-Path $workspaceRoot "MeppAIWorkspace\docs\mle"
$outputPath = Join-Path $outputDirectory ("gate2-" + $RunId + ".json")
$startUnixMilliseconds = [DateTimeOffset]::UtcNow.AddMinutes($LeadMinutes).ToUnixTimeMilliseconds()

$fixture = [ordered]@{
    version = 2
    streamId = "mle-gate2-" + $RunId
    generation = 1
    sequence = 0
    presentationStartUnixMs = $startUnixMilliseconds
    frameTimesMs = @(0, 1000, 2000)
    targetIds = @(1, 2)
    positions = @(
        0.5, 0, 0,
        0, 0.5, 0,
        2, 0, 0,
        0, 1.5, 0,
        0.5, 0, 0,
        0, 0.5, 0
    )
    rotations = @(
        0, 0, 0, 1,
        0, 0, 0, 1,
        0, 0.7071068, 0, 0.7071068,
        0, 0, 0.7071068, 0.7071068,
        0, 0, 0, 1,
        0, 0, 0, 1
    )
    isFinal = $true
}

New-Item -ItemType Directory -Path $outputDirectory -Force | Out-Null
$json = $fixture | ConvertTo-Json -Compress -Depth 4
$utf8WithoutBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($outputPath, $json, $utf8WithoutBom)

$publicUrl = "https://meppgroup.github.io/MeppAIWorkspace/mle/" + [System.IO.Path]::GetFileName($outputPath)

Write-Output ("File=" + $outputPath)
Write-Output ("URL=" + $publicUrl)
Write-Output ("StartUnixMs=" + $startUnixMilliseconds)
Write-Output ("StartUtc=" + [DateTimeOffset]::FromUnixTimeMilliseconds($startUnixMilliseconds).ToString("u"))
