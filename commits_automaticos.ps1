# Hasta la Ultima Trucha - Subida automatica a GitHub.
# Revisa cada 30 segundos si cambiaste algo en el proyecto. Cuando dejas de hacer cambios
# por 1 minuto (por ejemplo, despues de guardar en Unity), hace un commit con un mensaje que
# dice que archivos cambiaron y lo sube a GitHub.
# Se puede abrir con doble clic (ventana visible) o dejarlo activado al prender la PC (oculto).
param([switch]$Oculto)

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


$log = Join-Path $raiz "subida_automatica.log"
function Anotar($t) {
    $linea = "[" + (Get-Date -Format "yyyy-MM-dd HH:mm") + "] " + $t
    Add-Content -Path $log -Value $linea -Encoding UTF8
    if (-not $Oculto) { Write-Host $linea }
}

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { Anotar "No encuentro Git. Instala Git for Windows."; if (-not $Oculto) { Read-Host "Enter para salir" }; exit 1 }
if (-not (Test-Path (Join-Path $raiz ".git"))) { Anotar "Primero usa 1_Subir_proyecto_primera_vez.bat"; if (-not $Oculto) { Read-Host "Enter para salir" }; exit 1 }
& git config user.name "Noemi Cielo Limache Cunyas"
& git config user.email "60760940@continental.edu.pe"
& git config i18n.commitEncoding utf-8

# que el registro no se suba a GitHub
$gi = Join-Path $raiz ".gitignore"
if ((Test-Path $gi) -and -not (Select-String -Path $gi -Pattern "subida_automatica.log" -SimpleMatch -Quiet)) { Add-Content $gi "`r`nsubida_automatica.log" }

# una sola copia a la vez
$candado = Join-Path $env:TEMP "hasta_la_ultima_trucha_subida.lock"
if (Test-Path $candado) {
    $pidViejo = Get-Content $candado -ErrorAction SilentlyContinue
    if ($pidViejo -and (Get-Process -Id $pidViejo -ErrorAction SilentlyContinue)) { Anotar "La subida automatica ya esta funcionando."; if (-not $Oculto) { Read-Host "Enter para salir" }; exit 0 }
}
Set-Content $candado $PID

function Mensaje-Automatico {
    $cambios = & git diff --cached --name-only
    $nombres = @()
    foreach ($c in $cambios) {
        if ($c -like "*.meta") { continue }
        $n = [System.IO.Path]::GetFileNameWithoutExtension($c)
        if (-not $n) { $n = [System.IO.Path]::GetFileName($c) }
        if ($c -like "*.unity") { $n = "escena " + $n }
        if ($nombres -notcontains $n) { $nombres += $n }
    }
    if ($nombres.Count -eq 0) { return "Actualiza archivos del proyecto" }
    $lista = ($nombres | Select-Object -First 4) -join ", "
    if ($nombres.Count -gt 4) { $lista += " y " + ($nombres.Count - 4) + " mas" }
    return "Actualiza " + $lista
}

if (-not $Oculto) {
    Titulo "Subida automatica ACTIVADA"
    Write-Host "  Cada vez que cambies algo y guardes, se sube solo a GitHub (al minuto)." -ForegroundColor Gray
    Write-Host "  Deja esta ventana abierta. Para detenerlo, cierrala." -ForegroundColor Gray
}
Anotar "Subida automatica iniciada"

$anterior = ""
$estable = 0
while ($true) {
    $estado = (& git status --porcelain) -join "`n"
    if ($estado) {
        if ($estado -eq $anterior) { $estable += 30 } else { $estable = 0 }
        $anterior = $estado
        if ($estable -ge 60) {
            & git add -A
            $m = Mensaje-Automatico
            if (Commit $m) {
                & git push -q 2>&1 | Out-Null
                if ($LASTEXITCODE -ne 0) {
                    & git pull -q --no-edit --rebase origin main 2>&1 | Out-Null
                    & git push -q -u origin main 2>&1 | Out-Null
                }
                if ($LASTEXITCODE -eq 0) { Anotar ("Subido: " + $m) } else { Anotar ("Commit guardado, pero no se pudo subir (sin internet?). Se intentara de nuevo: " + $m) }
            }
            $anterior = ""; $estable = 0
        }
    } else {
        # sin cambios: reintenta subir commits que quedaron pendientes
        $pend = & git rev-list --count "@{u}..HEAD" 2>$null
        if ($pend -and [int]$pend -gt 0) {
            & git push -q 2>&1 | Out-Null
            if ($LASTEXITCODE -eq 0) { Anotar "Subidos $pend commits pendientes" }
        }
        $anterior = ""; $estable = 0
    }
    Start-Sleep -Seconds 30
}
