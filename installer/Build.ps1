# Run in PowerShell 7 on Windows. Pass -NextBuild to advance the fourth version field.
param([switch]$NextBuild, [string]$Wix = "wix", [ValidateSet("x64","arm64")][string]$Arch = "x64")
$ErrorActionPreference = "Stop"
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $project = Get-Content 0xVOID.csproj -Raw
    $number = [int]([xml]$project).Project.PropertyGroup.BuildNumber
    if ($NextBuild) { $number++ }
    if ($number -gt 65534) { throw "Start a new release before incrementing this build." }
    dotnet publish 0xVOID.csproj -r win-$Arch -c Release --self-contained true "-p:BuildNumber=$number" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o "obj\package\$Arch\publish"
    if ($LASTEXITCODE) { throw "Publish failed." }
    $version = (Get-Item "obj\package\$Arch\publish\0xVOID.exe").VersionInfo.FileVersion
    if (([version]$version).Revision -ne $number) { throw "Version mismatch: $version" }
    & $Wix build installer\Player.wxs -arch $Arch -d "Version=$version" -d "TargetArch=$Arch" -intermediateFolder "obj\package\$Arch\wix" -out "bin\installer\0xVOID-$version-win-$Arch.msi"
    if ($LASTEXITCODE) { throw "MSI build failed." }
    if ($NextBuild) {
        ($project -replace '<BuildNumber>\d+</BuildNumber>', "<BuildNumber>$number</BuildNumber>") | Set-Content 0xVOID.csproj -NoNewline
    }
} finally {
    Pop-Location
}
