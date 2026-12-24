# TEST GOTOWEJ GRY NA PRAWDZIWYM WINDOWSIE (właściciel 24.12.2026 18:46: „Sprawdź czy odpala i zrób zdjęcie kasyna w środku i promenady”, „tych budynków, co miały wejście w tej wersji”).
# Najpierw gra dokładnie taka, jaka jest w wydaniu: POBIERZ_GRE.bat, start, wejście do miasta. Potem kopia z aparatem (Aparat.cs), który staje w miejscach z listy i robi zdjęcia.
# Maszyna nie ma karty graficznej (rysuje procesor), więc test mówi, czy gra działa i jak wygląda, a nie ile ma klatek.
param([string]$Tag, [string]$Repo, [string]$Nr)
$ErrorActionPreference = 'Continue'; trap { Write-Host "BRAX_TEST błąd: $_"; continue }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
Add-Type -Namespace W -Name U -MemberDefinition '[DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, System.UIntPtr x); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h); [DllImport("user32.dll")] public static extern bool ShowWindow(System.IntPtr h, int c); [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, P, D; } [DllImport("user32.dll")] public static extern bool GetClientRect(System.IntPtr h, out R r); [DllImport("user32.dll")] public static extern bool ClientToScreen(System.IntPtr h, ref R r); [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y); [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, uint d, System.UIntPtr e);'
$jpg = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
$jak = New-Object System.Drawing.Imaging.EncoderParameters 1; $jak.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), ([long]86)

Get-PSDrive -PSProvider FileSystem | ForEach-Object { Write-Host "BRAX_TEST dysk $($_.Name) wolne $([math]::Round($_.Free/1GB)) GB" }
$dysk = (Get-PSDrive -PSProvider FileSystem | Sort-Object Free -Descending | Select-Object -First 1)
$dom = "$($dysk.Root)gracz"; $rap = "$($dysk.Root)raport"; New-Item -ItemType Directory -Force $dom, $rap | Out-Null

function Zdjecie([string]$n) { $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $o = New-Object System.Drawing.Bitmap $b.Width, $b.Height; $g = [System.Drawing.Graphics]::FromImage($o); try { $g.CopyFromScreen(0, 0, 0, 0, $o.Size); $o.Save("$rap\$n.jpg", $jpg, $jak) } catch { Write-Host "BRAX_TEST zdjęcie $n nieudane: $_" } finally { $g.Dispose(); $o.Dispose() } }
function Okno($p) { $p.Refresh(); if ($p.MainWindowHandle -ne 0) { [W.U]::ShowWindow($p.MainWindowHandle, 9) | Out-Null; [W.U]::SetForegroundWindow($p.MainWindowHandle) | Out-Null } }
# klawisz trzymany dłużej niż klatka, bo bez karty graficznej klatka może trwać sekundę
function Klawisz([byte]$k, [int]$ms = 1500) { [W.U]::keybd_event($k, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds $ms; [W.U]::keybd_event($k, 0, 2, [UIntPtr]::Zero); Start-Sleep -Milliseconds 700 }
# myszka w miejscu podanym jako część okna gry; wciśnięta dłużej niż klatka
function Klik($p, [double]$x, [double]$y) { $p.Refresh(); $r = New-Object 'W.U+R'; [W.U]::GetClientRect($p.MainWindowHandle, [ref]$r) | Out-Null; $w = $r.P; $h = $r.D; $r.L = 0; $r.T = 0; [W.U]::ClientToScreen($p.MainWindowHandle, [ref]$r) | Out-Null; $a = [int]($r.L + $x * $w); $b = [int]($r.T + $y * $h); [W.U]::SetCursorPos($a, $b) | Out-Null; Start-Sleep -Milliseconds 1500; [W.U]::mouse_event(2, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 1500; [W.U]::mouse_event(4, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 700; return "$a,$b okno $w x $h" }
function Dziennik([string]$f) { if (Test-Path $f) { try { $s = [IO.File]::Open($f, 'Open', 'Read', 'ReadWrite'); $r = New-Object IO.StreamReader $s; $t = $r.ReadToEnd(); $r.Dispose(); return $t } catch { } } return '' }
function Czekaj([string]$f, [string]$wzor, [int]$sek, $p) { $k = (Get-Date).AddSeconds($sek); while ((Get-Date) -lt $k -and -not $p.HasExited) { if ((Dziennik $f) -match $wzor) { return $true }; Start-Sleep 3 }; return $false }
function Pamiec($p) { $p.Refresh(); if ($p.HasExited) { return 'program zamknięty, kod ' + $p.ExitCode }; $o = Get-CimInstance Win32_OperatingSystem; "gra {0:N1} GB (z wymianą {1:N1}), wolne w komputerze {2:N1} GB" -f ($p.WorkingSet64 / 1GB), ($p.PrivateMemorySize64 / 1GB), ($o.FreePhysicalMemory / 1MB) }
function Bledy([string]$f, [string]$co) { $l = (Dziennik $f) -split "`n" | Where-Object { $_ -match 'Exception|^Error|Crash|out of memory|could not|failed' -and $_ -notmatch 'errors?=0' } | ForEach-Object { $_.Trim() -replace '\d+', 'N' } | Group-Object | Sort-Object Count -Descending; Write-Host "BRAX_TEST $co rodzajów błędów w dzienniku: $(@($l).Count)"; $l | Select-Object -First 25 | ForEach-Object { Write-Host "BRAX_TEST_BLAD $($_.Count) x $($_.Name.Substring(0, [math]::Min(220, $_.Name.Length)))" } }
# dziennik jest otwarty przez grę, więc do paczki idzie jego kopia
function Wyslij([string]$czesc) { $z = "$($dysk.Root)zdjecia-$Nr-$czesc.zip"; $k = "$($dysk.Root)paczka"; Remove-Item $z, $k -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force $k | Out-Null; Get-ChildItem $rap -Recurse -File | Where-Object Extension -in '.jpg', '.txt' | Copy-Item -Destination $k; Get-ChildItem $rap -Filter *.log | ForEach-Object { [IO.File]::WriteAllText("$k\$($_.Name)", (Dziennik $_.FullName)) }; Compress-Archive -Path "$k\*" -DestinationPath $z -Force; gh release upload miasto-mistrzow-windows-dziennik $z --repo $Repo --clobber; Write-Host "BRAX_TEST wysłane $czesc $([math]::Round((Get-Item $z).Length/1MB,1)) MB" }
function Wlacz([string]$log, [string[]]$dod) { $p = Start-Process $exe -ArgumentList (@('-force-d3d11-warp', '-screen-width', '1280', '-screen-height', '720', '-screen-fullscreen', '0', '-logFile', "`"$log`"") + $dod) -PassThru; $null = $p.Handle; return $p }
function Start_($p, [string]$log) { if (-not (Czekaj $log 'BRAXHORN_START ekran startowy' 420 $p)) { Write-Host 'BRAX_TEST ekran startowy się nie pokazał'; return $false }; Start-Sleep 12; for ($i = 0; $i -lt 12 -and (Dziennik $log) -notmatch 'BRAXHORN_START wybrano: START'; $i++) { Okno $p; if ($i % 3 -lt 1 -or (Dziennik $log) -notmatch 'bez obrazu') { Klawisz 13 } else { $gdzie = Klik $p .347 .63; if ($i -lt 3) { Write-Host "BRAX_TEST klik $gdzie" } }; Start-Sleep 4 }; $ok = (Dziennik $log) -match 'BRAXHORN_START wybrano: START'; Write-Host "BRAX_TEST START wciśnięty: $ok"; return $ok }

# 1. pobranie dokładnie tak, jak zrobi to gracz
$t0 = Get-Date; $env:USERPROFILE = $dom
# wydanie może się jeszcze budować: .bat trafia do niego na samym końcu
while (((Get-Date) - $t0).TotalMinutes -lt 85) { curl.exe -sIL --fail -o NUL "https://github.com/$Repo/releases/download/$Tag/POBIERZ_GRE.bat"; if (-not $LASTEXITCODE) { break }; Start-Sleep 45 }; Write-Host "BRAX_TEST wydanie $Tag jest po $([math]::Round(((Get-Date)-$t0).TotalMinutes)) min"; $t0 = Get-Date
curl.exe -sL --fail --retry 5 -o "$dom\POBIERZ_GRE.bat" "https://github.com/$Repo/releases/download/$Tag/POBIERZ_GRE.bat"; if ($LASTEXITCODE) { Write-Host "BRAX_TEST brak pliku do pobrania w $Tag"; exit 1 }
cmd /c "`"$dom\POBIERZ_GRE.bat`" < nul"; Write-Host "BRAX_TEST pobieranie i rozpakowanie: kod $LASTEXITCODE, minut $([math]::Round(((Get-Date)-$t0).TotalMinutes))"
Start-Sleep 5; Get-Process 'Miasto Mistrzow' -ErrorAction SilentlyContinue | Stop-Process -Force; Start-Sleep 5
$exe = "$dom\BRAXHORN\BRAXHORN Miasto Mistrzow\Miasto Mistrzow.exe"; if (-not (Test-Path $exe)) { Write-Host 'BRAX_TEST gra się nie rozpakowała'; Get-ChildItem "$dom\BRAXHORN" | Format-Table Name, Length; exit 1 }
$roz = (Get-ChildItem "$dom\BRAXHORN" -Recurse -File | Measure-Object Length -Sum).Sum; Write-Host "BRAX_TEST gra na dysku $([math]::Round($roz/1GB,1)) GB"

# 2. gra bez żadnych zmian: czy się włącza i wchodzi do miasta
$log = "$rap\gracz.log"; $p = Wlacz $log @(); $wMiescie = $false
if (Start_ $p $log) {
    $s = Get-Date; foreach ($m in 1, 3) { while (((Get-Date) - $s).TotalMinutes -lt $m -and -not $p.HasExited) { Start-Sleep 2 }; if ($p.HasExited) { break }; Okno $p; Start-Sleep 1; Zdjecie ('gracz-minuta-{0:00}' -f $m); Write-Host "BRAX_TEST minuta $m`: $(Pamiec $p)" }
    if (-not $p.HasExited) { $wMiescie = $true; foreach ($r in 1..1) { Okno $p; Klawisz 0x57 6000; Zdjecie "gracz-krok-$r" }; Write-Host "BRAX_TEST po chodzeniu: $(Pamiec $p)" }
} else { Zdjecie 'gracz-bez-startu' }
Write-Host "BRAX_TEST gracz: działa do końca $(-not $p.HasExited); $(Pamiec $p)"; if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit(20000) | Out-Null }; Bledy $log 'gracz'; Wyslij 'gracz'

# 3. kopia z aparatem: osobna biblioteka obok gry, plik gry zostaje bez zmian
$dane = "$(Split-Path $exe)\Miasto Mistrzow_Data"; $m = "$dane\Managed"
$csc = Get-ChildItem 'C:\Program Files\dotnet\sdk' -Recurse -Filter csc.dll | Where-Object FullName -match 'bincore' | Select-Object -Last 1 -ExpandProperty FullName
$ref = Get-ChildItem $m -Filter *.dll | Where-Object { $_.Name -match '^(UnityEngine|Assembly-CSharp|mscorlib|netstandard|System)' } | ForEach-Object { "-r:`"$($_.FullName)`"" }
Set-Content "$rap\ref.rsp" $ref; dotnet $csc -nologo -noconfig -nostdlib -langversion:latest -target:library "-out:$m\BraxAparat.dll" "@$rap\ref.rsp" "$PSScriptRoot\Aparat.cs" | Where-Object { $_ -match 'error' } | Select-Object -First 20 | ForEach-Object { Write-Host "BRAX_TEST_KOMPILACJA $_" }
if (-not (Test-Path "$m\BraxAparat.dll")) { Write-Host 'BRAX_TEST aparat się nie skompilował'; exit 1 }
$j = Get-Content "$dane\ScriptingAssemblies.json" -Raw | ConvertFrom-Json; $j.names += 'BraxAparat.dll'; $j.types += 16; [IO.File]::WriteAllText("$dane\ScriptingAssemblies.json", ($j | ConvertTo-Json -Depth 5 -Compress))
$j = Get-Content "$dane\RuntimeInitializeOnLoads.json" -Raw | ConvertFrom-Json; $j.root += [pscustomobject]@{ assemblyName = 'BraxAparat'; nameSpace = ''; className = 'BraxAparat'; methodName = 'Wlacz'; loadTypes = 0; isUnityClass = $false }; [IO.File]::WriteAllText("$dane\RuntimeInitializeOnLoads.json", ($j | ConvertTo-Json -Depth 5 -Compress))
$env:BRAX_APARAT_DIR = "$rap\miejsca"; New-Item -ItemType Directory -Force $env:BRAX_APARAT_DIR | Out-Null; $log2 = "$rap\aparat.log"; $p = Wlacz $log2 @(); $s = Get-Date; $wys = Get-Date
while (-not $p.HasExited -and ((Get-Date) - $s).TotalMinutes -lt 45 -and -not (Test-Path "$($env:BRAX_APARAT_DIR)\koniec.txt")) {
    Start-Sleep 30; Okno $p; if (((Get-Date) - $wys).TotalMinutes -ge 2.5) { $wys = Get-Date; Write-Host "BRAX_TEST aparat: plików $(@(Get-ChildItem $env:BRAX_APARAT_DIR).Count), $(Pamiec $p)"; (Dziennik $log2) -split "`n" | Where-Object { $_ -match '^BRAX_APARAT' } | Select-Object -Last 3 | ForEach-Object { Write-Host $_.Trim() }; Wyslij 'miejsca' }
}
Start-Sleep 5; if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit(20000) | Out-Null }; (Dziennik $log2) -split "`n" | Where-Object { $_ -match '^BRAX_APARAT (zdj|BŁ|bez|miasto|KONIEC)' } | ForEach-Object { Write-Host $_.Trim() }; Bledy $log2 'aparat'; Wyslij 'miejsca'
Write-Host "BRAX_TEST_KONIEC w mieście: $wMiescie, zdjęć $(@(Get-ChildItem $env:BRAX_APARAT_DIR -Include *.jpg -Recurse).Count)"; if (-not $wMiescie) { exit 1 }
