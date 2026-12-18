param(
    [string]$GameExe = (Join-Path $PSScriptRoot "Holo vs Robo.exe")
)

if (-not (Test-Path -LiteralPath $GameExe)) {
    Write-Error "Game executable not found: $GameExe"
    exit 1
}

$stream = [System.IO.File]::OpenRead($GameExe)
try {
    $reader = [System.IO.BinaryReader]::new($stream)
    $stream.Position = 0x3C
    $peOffset = $reader.ReadInt32()
    $stream.Position = $peOffset + 4
    $machine = $reader.ReadUInt16()
    switch ($machine) {
        0x014c { $arch = "x86 (32-bit)"; $package = "BepInEx_win_x86_5.4.23.6.zip" }
        0x8664 { $arch = "x64 (64-bit)"; $package = "BepInEx_win_x64_5.4.23.6.zip" }
        0xAA64 { $arch = "ARM64"; $package = "No matching Windows x86/x64 package identified" }
        default { $arch = "Unknown PE machine 0x{0:X4}" -f $machine; $package = "Check the executable manually" }
    }
    Write-Host "Executable: $GameExe"
    Write-Host "Architecture: $arch"
    Write-Host "Matching BepInEx package: $package"
}
finally {
    $stream.Dispose()
}