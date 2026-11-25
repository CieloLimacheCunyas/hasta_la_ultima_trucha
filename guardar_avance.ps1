# Hasta la Ultima Trucha - Guarda un avance ahora mismo con TU propio mensaje.

# ---------- comun ----------
$ErrorActionPreference = "Continue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$raiz = $PSScriptRoot
Set-Location $raiz
$R = "Assets/HastaLaUltimaTrucha_Recursos"
$utf8 = New-Object System.Text.UTF8Encoding $false

function Titulo($t) { Write-Host ""; Write-Host "=== $t ===" -ForegroundColor Cyan }
function Ok($t) { Write-Host "  OK  $t" -ForegroundColor Green }
function Aviso($t) { Write-Host "  !!  $t" -ForegroundColor Yellow }


function Revisar-Requisitos {
    if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
        Write-Host "No encuentro Git. Instala 'Git for Windows' desde https://git-scm.com/download/win y vuelve a abrir este archivo." -ForegroundColor Red
        Read-Host "Pulsa Enter para salir"; exit 1
    }
    if (-not (Test-Path (Join-Path $raiz "Assets"))) {
        Write-Host "Este archivo debe estar en la carpeta del proyecto de Unity (la que tiene Assets, Packages y ProjectSettings)." -ForegroundColor Red
        Read-Host "Pulsa Enter para salir"; exit 1
    }
}

function Commit($mensaje) {
    $staged = & git diff --cached --name-only
    if (-not $staged) { return $false }
    $f = Join-Path $env:TEMP "mensaje_commit.txt"
    [System.IO.File]::WriteAllText($f, $mensaje, $utf8)
    & git commit -q -F $f | Out-Null
    Ok $mensaje
    return $true
}

function Agregar($ruta) {
    # agrega un archivo o carpeta y su .meta (si existen)
    foreach ($p in @($ruta, "$ruta.meta")) {
        if (Test-Path -LiteralPath (Join-Path $raiz $p)) { & git add -- "$p" 2>$null | Out-Null }
    }
}

function Agregar-Script($nombre) {
    # busca el .cs en cualquier carpeta del juego (Scripts, Scripts/Juego, Editor...)
    $base = Join-Path $raiz $R
    if (-not (Test-Path $base)) { return }
    Get-ChildItem -Path $base -Recurse -Filter "$nombre.cs" -File | ForEach-Object {
        $rel = $_.FullName.Substring($raiz.Length + 1).Replace("\", "/")
        Agregar $rel
    }
}

function Subir {
    Write-Host "  Subiendo a GitHub..." -ForegroundColor Gray
    & git push -q 2>&1 | Out-Null
    if ($LASTEXITCODE -ne 0) {
        & git pull -q --no-edit --allow-unrelated-histories origin main 2>&1 | Out-Null
        & git push -q -u origin main 2>&1 | Out-Null
    }
    if ($LASTEXITCODE -eq 0) { Ok "Subido a GitHub" } else { Aviso "No se pudo subir. Revisa tu internet o tu inicio de sesion en GitHub." }
}

Revisar-Requisitos
if (-not (Test-Path (Join-Path $raiz ".git"))) { Write-Host "Primero usa 1_Subir_proyecto_primera_vez.bat" -ForegroundColor Red; Read-Host "Enter para salir"; exit 1 }
& git config user.name "Noemi Cielo Limache Cunyas"
& git config user.email "60760940@continental.edu.pe"
& git config i18n.commitEncoding utf-8
Titulo "Guardar avance en GitHub"
& git add -A
$hay = & git diff --cached --name-only
if (-not $hay) { Aviso "No hay cambios nuevos para guardar."; Read-Host "Enter para cerrar"; exit 0 }
Write-Host "Archivos que cambiaron:" -ForegroundColor White
$hay | Where-Object { $_ -notlike "*.meta" } | Select-Object -First 15 | ForEach-Object { Write-Host "   $_" -ForegroundColor Gray }
Write-Host ""
$m = Read-Host "Escribe que hiciste (por ejemplo: Menu nocturno con mapa del valle)"
if (-not $m) { $m = "Avance del proyecto" }
if (Commit $m) { Subir }
Read-Host "Pulsa Enter para cerrar"
