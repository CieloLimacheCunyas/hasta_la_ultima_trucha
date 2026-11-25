# Hasta la Ultima Trucha - Apaga la subida automatica.
$vbs = Join-Path ([Environment]::GetFolderPath("Startup")) "HastaLaUltimaTrucha_SubidaAutomatica.vbs"
if (Test-Path $vbs) { Remove-Item $vbs }
$candado = Join-Path $env:TEMP "hasta_la_ultima_trucha_subida.lock"
if (Test-Path $candado) {
    $p = Get-Content $candado -ErrorAction SilentlyContinue
    if ($p) { Stop-Process -Id $p -ErrorAction SilentlyContinue }
    Remove-Item $candado -ErrorAction SilentlyContinue
}
Write-Host ""
Write-Host "=== Subida automatica DESACTIVADA ===" -ForegroundColor Yellow
Write-Host "  Ya no se subira sola. Puedes volver a activarla con 4_Activar_subida_automatica.bat"
Read-Host "Pulsa Enter para cerrar"
