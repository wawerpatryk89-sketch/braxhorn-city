# MIASTO MISTRZOW: projekt Unity z GitHuba na ten komputer. Mozna przerwac i uruchomic ponownie: zrobione paczki sa pomijane.
param([string]$Zrodlo = 'https://github.com/wawerpatryk89-sketch/braxhorn-city/releases/download/miasto-mistrzow-projekt-unity', [string]$Klucz = "$PSScriptRoot\klucz.xml", [string]$Cel = "$PSScriptRoot\..\Projekt")
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
# bez znacznika BOM na wejsciu programu tar (konsola w UTF-8 dopisuje go na poczatku strumienia)
try { [Console]::InputEncoding = New-Object System.Text.UTF8Encoding $false } catch { }
$Cel = [IO.Path]::GetFullPath($Cel); $rob = "$PSScriptRoot\pobrane"; New-Item -ItemType Directory -Force $Cel, $rob | Out-Null; $dziennik = "$PSScriptRoot\postep.txt"
function Pisz($t) { Write-Host $t; Add-Content -Path $dziennik -Value ((Get-Date -Format 'HH:mm:ss') + ' ' + $t) -Encoding UTF8 }
$lokalnie = Test-Path $Zrodlo
function Adres($n) { "$Zrodlo/$n" }
if ($lokalnie) { Copy-Item "$Zrodlo\projekt.json" "$rob\projekt.json" -Force } else { & curl.exe -sSL --fail --retry 8 --retry-delay 5 -o "$rob\projekt.json" (Adres 'projekt.json'); if ($LASTEXITCODE) { throw 'Brak listy paczek na GitHubie' } }
$spis = Get-Content "$rob\projekt.json" -Raw | ConvertFrom-Json
function Bajty([string]$h) { $b = New-Object byte[] ($h.Length / 2); for ($i = 0; $i -lt $b.Length; $i++) { $b[$i] = [Convert]::ToByte($h.Substring(2 * $i, 2), 16) }; , $b }
$rsa = New-Object System.Security.Cryptography.RSACryptoServiceProvider; $rsa.FromXmlString((Get-Content $Klucz -Raw)); $aesKlucz = $rsa.Decrypt((Bajty $spis.klucz), $true)
$wolne = (Get-PSDrive ($Cel.Substring(0, 1))).Free; $razem = $spis.paczki.Count
Pisz ("Projekt: " + $razem + " paczek, po rozpakowaniu " + [math]::Round($spis.razem / 1GB) + " GB. Wolne na dysku: " + [math]::Round($wolne / 1GB) + " GB")
$zrobione = @($spis.paczki | Where-Object { Test-Path "$rob\$($_.n).ok" }).Count
if ($zrobione -eq 0 -and $wolne -lt ($spis.razem * 1.08 + 6GB)) { Pisz 'ZA MALO MIEJSCA NA DYSKU'; exit 2 }
$tar = "$env:SystemRoot\System32\tar.exe"; $sciaga = @{}
function Sciagaj($p) { if ($sciaga.ContainsKey($p.n) -or (Test-Path "$rob\$($p.n).ok")) { return }
    if ($lokalnie) { Copy-Item "$Zrodlo\$($p.n)" "$rob\$($p.n)" -Force; $sciaga[$p.n] = $null; return }
    if ((Test-Path "$rob\$($p.n)") -and (Get-Item "$rob\$($p.n)").Length -ge $p.b) { $sciaga[$p.n] = $null; return }
    $q = Start-Process curl.exe -ArgumentList '-sSL', '--fail', '--retry', '20', '--retry-delay', '5', '--retry-all-errors', '-C', '-', '-o', "`"$rob\$($p.n)`"", (Adres $p.n) -PassThru -WindowStyle Hidden; $null = $q.Handle; $sciaga[$p.n] = $q }
$start = Get-Date
for ($i = 0; $i -lt $razem; $i++) {
    $p = $spis.paczki[$i]; if (Test-Path "$rob\$($p.n).ok") { continue }
    for ($proba = 1; ; $proba++) {
        for ($k = $i; $k -lt [math]::Min($i + 4, $razem); $k++) { Sciagaj $spis.paczki[$k] }
        if ($sciaga[$p.n]) { $sciaga[$p.n].WaitForExit() }
        $plik = "$rob\$($p.n)"; if ((Test-Path $plik) -and (Get-Item $plik).Length -eq $p.b -and (Get-FileHash $plik -Algorithm SHA256).Hash -eq $p.h) { break }
        if ($proba -ge 5) { Pisz "Paczka $($p.n) nie chce sie pobrac. Uruchom ponownie."; exit 3 }
        Remove-Item $plik -Force -ErrorAction SilentlyContinue; $sciaga.Remove($p.n)
    }
    $aes = [System.Security.Cryptography.Aes]::Create(); $aes.Mode = 'CBC'; $aes.Padding = 'PKCS7'; $aes.Key = $aesKlucz; $aes.IV = (Bajty $p.iv)
    $psi = New-Object System.Diagnostics.ProcessStartInfo $tar, ('--options hdrcharset=UTF-8 -xf - -C "' + $Cel + '"'); $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true; $psi.RedirectStandardError = $true; $psi.CreateNoWindow = $true
    $t = [System.Diagnostics.Process]::Start($psi); $blad = $t.StandardError.ReadToEndAsync(); $we = [IO.File]::OpenRead($plik)
    try { $cs = New-Object System.Security.Cryptography.CryptoStream $we, $aes.CreateDecryptor(), 'Read'; $cs.CopyTo($t.StandardInput.BaseStream, 4MB); $t.StandardInput.Close(); $cs.Dispose() } catch { Pisz ("Blad: " + $_.Exception.Message) } finally { $we.Dispose() }
    $t.WaitForExit(); if ($t.ExitCode -ne 0) { Pisz ("Rozpakowanie $($p.n): " + $blad.Result.Substring(0, [math]::Min(600, $blad.Result.Length))); exit 4 }
    Set-Content "$rob\$($p.n).ok" 'ok'; Remove-Item $plik -Force; $m = [math]::Round(((Get-Date) - $start).TotalMinutes)
    Pisz ("Gotowe " + ($i + 1) + " z " + $razem + "  (" + [math]::Round(100 * ($i + 1) / $razem) + "%), minut " + $m)
}
Pisz 'PROJEKT GOTOWY. Mozna otworzyc w Unity Hub.'
