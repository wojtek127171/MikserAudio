# Buduje App\MikserTest46.exe (Verify46.cs). Uruchomienie przełącza prawdziwe urządzenia audio.
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs=Get-ChildItem App\NAudio*.dll | ForEach-Object { "/r:$($_.FullName)" }
& "$fw\csc.exe" /nologo /codepage:65001 /platform:x64 /r:"$fw\netstandard.dll" $refs /optimize+ /main:Verify /out:App\MikserTest46.exe Audio43.cs Capture.cs Easy46.cs Route.cs Verify46.cs
if($LASTEXITCODE -ne 0){ throw "Kompilacja nie powiodla sie (csc: $LASTEXITCODE)." }
