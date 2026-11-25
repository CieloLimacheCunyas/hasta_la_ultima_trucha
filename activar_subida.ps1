# Hasta la Ultima Trucha - Activa la subida automatica al prender la computadora (oculta).
$raiz = $PSScriptRoot
$script = Join-Path $raiz "commits_automaticos.ps1"
$inicio = [Environment]::GetFolderPath("Startup")
$vbs = Join-Path $inicio "HastaLaUltimaTrucha_SubidaAutomatica.vbs"
$cmd = 'powershell -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File ""' + $script + '"" -Oculto'
$txt = 'CreateObject("WScript.Shell").Run "' + $cmd + '", 0, False'
[System.IO.File]::WriteAllText($vbs, $txt, [System.Text.Encoding]::Unicode)
Start-Process "wscript.exe" -ArgumentList ('"' + $vbs + '"')
Write-Host ""
Write-Host "=== Subida automatica ACTIVADA ===" -ForegroundColor Green
Write-Host "  Ya esta funcionando, escondida."
Write-Host "  Arranca sola cada vez que prendas la computadora."
Write-Host "  Cada vez que cambies algo y guardes en Unity, se sube a GitHub al minuto."
Write-Host "  Para ver lo que subio, abre el archivo subida_automatica.log de esta carpeta."
Write-Host "  Para apagarla, usa 5_Desactivar_subida_automatica.bat"
Read-Host "Pulsa Enter para cerrar"
