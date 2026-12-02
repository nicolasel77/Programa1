# Publica una versión nueva de Programa1 en la carpeta de la red.
# Se usa con Publicar_Programa1.bat (doble clic). Antes hay que compilar en Release.
#
# Qué hace:
#   1. Toma la compilación Release más reciente de Programa1 (bin\Release o bin\x64\Release).
#   2. La copia a <CarpetaRed>\Versiones\<fecha_hora>\ (carpeta nueva: no molesta a nadie).
#   3. Escribe <CarpetaRed>\Versiones\actual.txt con el nombre de esa versión.
#   4. Copia Iniciar_Programa1.exe a <CarpetaRed> si cambió.
#   5. Deja solo las últimas 5 versiones.

# ===== CONFIGURAR UNA SOLA VEZ: carpeta compartida desde donde todos abren Programa1 =====
$CarpetaRed = '\\192.168.1.11\d\Sistema\P2'
# ===========================================================================================

$ErrorActionPreference = 'Stop'
$repo = $PSScriptRoot | Split-Path -Parent

function Salir($mensaje, $codigo) {
    Write-Host ''
    Write-Host $mensaje
    Read-Host 'Enter para cerrar' | Out-Null
    exit $codigo
}

if (-not (Test-Path $CarpetaRed)) {
    Salir "No se encuentra la carpeta de red '$CarpetaRed'. Revisala en Publicacion\Publicar_Programa1.ps1" 1
}

$candidatos = @(
    (Join-Path $repo 'Programa1\bin\Release\Programa1.exe'),
    (Join-Path $repo 'Programa1\bin\x64\Release\Programa1.exe')
) | Where-Object { Test-Path $_ } | ForEach-Object { Get-Item $_ } | Sort-Object LastWriteTime -Descending

if (-not $candidatos) {
    Salir 'No se encontró Programa1.exe compilado. Compilá la solución en Release en Visual Studio y volvé a probar.' 1
}
$exe = $candidatos[0]
$origen = $exe.DirectoryName

Write-Host "Versión a publicar: $origen"
Write-Host ("Compilada: " + $exe.LastWriteTime.ToString('dd/MM/yyyy HH:mm'))
if ($exe.LastWriteTime -lt (Get-Date).AddHours(-2)) {
    Write-Host 'ATENCIÓN: la compilación tiene más de 2 horas. ¿Te olvidaste de compilar en Release?'
}
Write-Host ''
$novedades = Read-Host 'Qué cambió en esta versión (opcional, Enter para dejar vacío)'
$ok = Read-Host '¿Publicar? (S/N)'
if ($ok -notmatch '^[sS]') { Salir 'Cancelado.' 0 }

$versiones = Join-Path $CarpetaRed 'Versiones'
$version = Get-Date -Format 'yyyy-MM-dd_HHmmss'
$destino = Join-Path $versiones $version
New-Item -ItemType Directory -Force -Path $destino | Out-Null

Write-Host "Copiando a $destino ..."
robocopy $origen $destino /E /XF *.pdb *.vshost.* version.txt lanzador.txt /XD app.publish /R:2 /W:2 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Salir 'Error copiando los archivos. No se publicó la versión.' 1 }

if ($novedades) {
    [IO.File]::WriteAllText((Join-Path $destino 'novedades.txt'), $novedades, [Text.Encoding]::UTF8)
}

# Recién ahora se marca como vigente: si la copia falló a la mitad, nadie la toma.
[IO.File]::WriteAllText((Join-Path $versiones 'actual.txt'), $version)

$lanzador = Join-Path $repo 'Lanzador\bin\Release'
if (Test-Path (Join-Path $lanzador 'Iniciar_Programa1.exe')) {
    robocopy $lanzador $CarpetaRed Iniciar_Programa1.exe Iniciar_Programa1.exe.config /R:2 /W:2 /NFL /NDL /NJH /NJS /NP | Out-Null
} elseif (-not (Test-Path (Join-Path $CarpetaRed 'Iniciar_Programa1.exe'))) {
    Write-Host 'ATENCIÓN: falta Iniciar_Programa1.exe en la carpeta de red (compilá el proyecto Lanzador en Release).'
}

Get-ChildItem $versiones -Directory | Sort-Object Name -Descending | Select-Object -Skip 5 |
    ForEach-Object { Remove-Item $_.FullName -Recurse -Force -ErrorAction SilentlyContinue }

Salir "Listo. Versión $version publicada. Cada usuario la toma la próxima vez que abra Programa1 (o desde el aviso amarillo del menú)." 0
