# MIASTO MISTRZOW: zamknieta paczka od kolegi (wyspa, arena, postac) z GitHuba do folderu BRAXHORN\paczki. Otwiera ja klucz.xml z tego komputera.
param([Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]{2,60}$')][string]$Galaz, [Parameter(Mandatory)][ValidatePattern('^[a-z0-9-]{2,40}$')][string]$Nazwa, [string]$Klucz, [string]$Cel)
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
# w PowerShell 5 $PSScriptRoot jest pusty w wartosciach domyslnych parametrow, dlatego dopiero tutaj
if (!$Klucz) { $Klucz = "$PSScriptRoot\klucz.xml" }; if (!$Cel) { $Cel = "$PSScriptRoot\..\paczki" }
try { [Console]::InputEncoding = New-Object System.Text.UTF8Encoding $false } catch { }
$Zrodlo = "https://raw.githubusercontent.com/wawerpatryk89-sketch/braxhorn-city/$Galaz/pc"; $Cel = [IO.Path]::GetFullPath("$Cel\$Nazwa"); $rob = "$PSScriptRoot\pobrane_paczki"; New-Item -ItemType Directory -Force $rob | Out-Null; $dziennik = "$PSScriptRoot\..\pilot\paczka_$Nazwa.txt"
function Pisz($t) { Write-Host $t; Add-Content -Path $dziennik -Value ((Get-Date -Format 'HH:mm:ss') + ' ' + $t) -Encoding UTF8 }
trap { Pisz ('BLAD: ' + $_.Exception.Message); exit 1 }
if (Test-Path $Cel) { Pisz "Folder juz jest: $Cel"; exit 2 }
& curl.exe -sSL --fail --retry 8 --retry-delay 5 -o "$rob\$Nazwa.json" "$Zrodlo/$Nazwa.json"; if ($LASTEXITCODE) { throw 'Brak spisu paczki na GitHubie' }
$spis = Get-Content "$rob\$Nazwa.json" -Raw | ConvertFrom-Json
function Bajty([string]$h) { $b = New-Object byte[] ($h.Length / 2); for ($i = 0; $i -lt $b.Length; $i++) { $b[$i] = [Convert]::ToByte($h.Substring(2 * $i, 2), 16) }; , $b }
$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider; $rsa.FromXmlString((Get-Content $Klucz -Raw)); $aesKlucz = $rsa.Decrypt((Bajty $spis.klucz), $true)
Pisz ("Paczka " + $Nazwa + ": plikow " + $spis.plikow + ", " + [math]::Round($spis.razem / 1MB) + " MB, kawalkow " + $spis.kawalki.Count)
if ((Get-PSDrive ($Cel.Substring(0, 1))).Free -lt ($spis.razem * 2 + 3GB)) { throw 'Za malo miejsca na dysku' }
foreach ($p in $spis.kawalki) {
    if ($p.n -notmatch '^[a-z0-9-]+-\d{3}\.bin$') { throw ('Dziwna nazwa kawalka: ' + $p.n) }
    $plik = "$rob\$($p.n)"
    for ($proba = 1; ; $proba++) {
        if ((Test-Path $plik) -and (Get-Item $plik).Length -eq $p.b -and (Get-FileHash $plik -Algorithm SHA256).Hash -eq $p.h) { break }
        if ($proba -gt 5) { throw ('Kawalek nie chce sie pobrac: ' + $p.n) }
        & curl.exe -sSL --fail --retry 8 --retry-delay 5 -o $plik "$Zrodlo/$($p.n)"
    }
    Pisz ('Pobrany ' + $p.n)
}
$tmp = "$Cel.tmp"; if (Test-Path $tmp) { Remove-Item $tmp -Recurse -Force }; New-Item -ItemType Directory -Force $tmp | Out-Null
$aes = [System.Security.Cryptography.Aes]::Create(); $aes.Mode = 'CBC'; $aes.Padding = 'PKCS7'; $aes.Key = $aesKlucz; $aes.IV = (Bajty $spis.iv)
$psi = New-Object System.Diagnostics.ProcessStartInfo "$env:SystemRoot\System32\tar.exe", ('--options hdrcharset=UTF-8 -xf - -C "' + $tmp + '"'); $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true; $psi.RedirectStandardError = $true; $psi.CreateNoWindow = $true
$t = [System.Diagnostics.Process]::Start($psi); $blad = $t.StandardError.ReadToEndAsync()
$cs = New-Object System.Security.Cryptography.CryptoStream $t.StandardInput.BaseStream, $aes.CreateDecryptor(), 'Write'
foreach ($p in $spis.kawalki) { $we = [IO.File]::OpenRead("$rob\$($p.n)"); try { $we.CopyTo($cs, 4MB) } finally { $we.Dispose() } }
$cs.FlushFinalBlock(); $cs.Dispose(); $t.WaitForExit(); if ($t.ExitCode -ne 0) { throw ('Rozpakowanie: ' + $blad.Result) }
$ile = @(Get-ChildItem $tmp -Recurse -File).Count; if ($ile -ne $spis.plikow) { throw "Plikow $ile zamiast $($spis.plikow)" }
Move-Item $tmp $Cel; foreach ($p in $spis.kawalki) { Remove-Item "$rob\$($p.n)" -Force }
Pisz "GOTOWE $ile plikow w $Cel"
