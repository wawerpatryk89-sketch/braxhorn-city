# Uruchamia narzedzie ruchow na tym komputerze. Nic nie instaluje i nic nie wysyla: dziala tylko pod adresem localhost.
param([int]$Port = 8080, [switch]$BezPrzegladarki)
$ErrorActionPreference = 'Stop'
$katalog = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot 'narzedzie')) + [IO.Path]::DirectorySeparatorChar
if (!(Test-Path ($katalog + 'index.html'))) { throw "Brak folderu narzedzie obok tego pliku: $katalog" }
$typy = @{ '.html' = 'text/html; charset=utf-8'; '.js' = 'text/javascript; charset=utf-8'; '.json' = 'application/json; charset=utf-8' }
$s = $null
foreach ($p in $Port..($Port + 20)) {
    $l = New-Object System.Net.HttpListener; $l.Prefixes.Add("http://localhost:$p/")
    try { $l.Start(); $s = $l; $Port = $p; break } catch { $l.Close() }
}
if (!$s) { throw 'Nie ma wolnego portu' }
Write-Host "Narzedzie dziala: http://localhost:$Port/"; Write-Host 'Zamknij to okno, zeby je wylaczyc.'
if (!$BezPrzegladarki) { Start-Process "http://localhost:$Port/" }
while ($s.IsListening) {
    $c = $s.GetContext(); $o = $c.Response
    try {
        $n = [Uri]::UnescapeDataString($c.Request.Url.AbsolutePath).TrimStart('/'); if (!$n) { $n = 'index.html' }
        $f = [IO.Path]::GetFullPath((Join-Path $katalog $n))
        if (!$f.StartsWith($katalog, [StringComparison]::OrdinalIgnoreCase) -or !(Test-Path -LiteralPath $f -PathType Leaf)) { $o.StatusCode = 404 }
        else {
            $b = [IO.File]::ReadAllBytes($f); $t = $typy[[IO.Path]::GetExtension($f).ToLowerInvariant()]; if (!$t) { $t = 'application/octet-stream' }
            $o.ContentType = $t; $o.ContentLength64 = $b.Length; if ($c.Request.HttpMethod -ne 'HEAD') { $o.OutputStream.Write($b, 0, $b.Length) }
        }
    } catch { try { $o.StatusCode = 500 } catch { } } finally { try { $o.Close() } catch { } }
}
