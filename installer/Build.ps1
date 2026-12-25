# Run in PowerShell 7 on Windows. Pass -NextBuild to advance the fourth version field.
param([switch]$NextBuild, [string]$Wix = "wix")
$ErrorActionPreference = "Stop"
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = Get-Content 0xVOID.csproj -Raw
    $number = [int]([xml]$project).Project.PropertyGroup.BuildNumber
    if ($NextBuild) { $number++ }
    if ($number -gt 65534) { throw "Start a new release before incrementing this build." }
    dotnet publish 0xVOID.csproj -r win-x64 -c Release --self-contained true "-p:BuildNumber=$number" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o obj\package\publish
    if ($LASTEXITCODE) { throw "Publish failed." }
    $version = (Get-Item obj\package\publish\0xVOID.exe).VersionInfo.FileVersion
    if (([version]$version).Revision -ne $number) { throw "Version mismatch: $version" }
    & $Wix build installer\Player.wxs -arch x64 -d "Version=$version" -intermediateFolder obj\package\wix -out "bin\installer\0xVOID-$version-win-x64.msi"
    if ($LASTEXITCODE) { throw "MSI build failed." }
    if ($NextBuild) {
        ($project -replace '<BuildNumber>\d+</BuildNumber>', "<BuildNumber>$number</BuildNumber>") | Set-Content 0xVOID.csproj -NoNewline
    }
} finally {
    Pop-Location
}
