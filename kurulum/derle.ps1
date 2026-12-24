# VetNexus kurulum dosyasını üretir: uygulamayı yayınlar, Inno Setup ile derler.
# Çıktı: kurulum\cikti\VetNexus-Kurulum-1.0.0.exe
$ErrorActionPreference = 'Stop'
$kok = $PSScriptRoot

if (-not (Test-Path "$kok\SqlLocalDB.msi")) {
    throw "SqlLocalDB.msi bulunamadı. KURULUM.md dosyasındaki 'LocalDB kurulum dosyası' adımına bakın."
}

$iscc = @("$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
          "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
          "$env:ProgramFiles\Inno Setup 6\ISCC.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 bulunamadı: winget install JRSoftware.InnoSetup" }

if (Test-Path "$kok\yayin") { Remove-Item "$kok\yayin" -Recurse -Force }
dotnet publish "$kok\..\desktop\VetNexus.UI\VetNexus.UI.csproj" -c Release -r win-x64 --self-contained true -o "$kok\yayin"
if ($LASTEXITCODE -ne 0) { throw "dotnet publish başarısız." }

& $iscc "$kok\VetNexus.iss"
if ($LASTEXITCODE -ne 0) { throw "Inno Setup derlemesi başarısız." }
Get-Item "$kok\cikti\*.exe"
