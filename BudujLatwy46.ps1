# Buduje App\MikserLatwy46.exe: jeden plik z wbudowanymi bibliotekami NAudio.Core i NAudio.Wasapi
# (ładowane z zasobów w Start.cs). Pozostałe pliki DLL w App służą tylko do kompilacji i testów.
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$refs=Get-ChildItem App\NAudio*.dll | ForEach-Object { "/r:$($_.FullName)" }
$embed=@('NAudio.Core','NAudio.Wasapi') | ForEach-Object { "/resource:App\$_.dll,$_.dll" }
& "$fw\csc.exe" /nologo /codepage:65001 /platform:x64 /r:"$fw\netstandard.dll" $refs $embed /optimize+ /target:winexe /main:Start /out:App\MikserLatwy46.exe Start.cs Audio43.cs Capture.cs Easy46.cs Route.cs
if($LASTEXITCODE -ne 0){ throw "Kompilacja nie powiodla sie (csc: $LASTEXITCODE)." }
