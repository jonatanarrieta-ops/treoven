# Publica Treoven para Windows de 64 y 32 bits y arma el instalador con Inno Setup 6.
# Uso, sin cambios por confirmar: .\instalador\crear-instalador.ps1   ->   artefactos\instalador\Treoven-Instalador-<versión>.exe
$ErrorActionPreference = 'Stop'
$raiz = Split-Path $PSScriptRoot -Parent
$proyecto = Join-Path $raiz 'src\Treoven.Desktop\Treoven.Desktop.csproj'
$publicado = Join-Path $raiz 'artefactos\publicado'

# Así cada instalador corresponde a un commit y se puede volver a armar.
function Get-CommitSinCambios {
    $cambios = git -C $raiz status --porcelain
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo consultar el estado de Git' }
    if ($cambios) { throw "Hay cambios sin confirmar en Git:`n$($cambios -join "`n")" }
    $actual = git -C $raiz rev-parse HEAD
    if ($LASTEXITCODE -ne 0) { throw 'No se pudo leer el commit de Git' }
    $actual
}
$commit = Get-CommitSinCambios

$iscc = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw 'No se encontró Inno Setup 6. Instálelo con: winget install JRSoftware.InnoSetup' }

[xml]$propiedades = Get-Content (Join-Path $raiz 'Directory.Build.props')
$version = ($propiedades.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ } | Select-Object -First 1)

function Copy-LicenciaDeDotnet([string] $Carpeta, [string] $Rid) {
    $paquete = "Microsoft.NETCore.App.Runtime.$Rid"
    $dependencias = Get-Content (Join-Path $Carpeta 'Treoven.deps.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    $publicada = $dependencias.libraries.PSObject.Properties.Name | Where-Object { $_ -like "runtimepack.$paquete/*" }
    if (-not $publicada) { throw "No se encontró la versión de .NET publicada para $Rid" }

    $paquetes = (dotnet nuget locals global-packages --list) -replace '^global-packages:\s*', ''
    if ($LASTEXITCODE -ne 0) { throw 'No se encontró la carpeta de paquetes de NuGet' }
    $origen = Join-Path $paquetes "$($paquete.ToLowerInvariant())\$(($publicada -split '/')[1])"
    foreach ($archivo in 'LICENSE.TXT', 'THIRD-PARTY-NOTICES.TXT') {
        $ruta = Join-Path $origen $archivo
        if (-not (Test-Path $ruta)) { throw "Falta la licencia de .NET: $ruta" }
        Copy-Item $ruta (Join-Path $Carpeta 'licencias')
    }
}

foreach ($rid in 'win-x64', 'win-x86') {
    $destino = Join-Path $publicado $rid
    if (Test-Path $destino) { Remove-Item $destino -Recurse -Force }
    # ReadyToRun precompila el código: el programa abre más rápido en equipos modestos.
    dotnet publish $proyecto -c Release -r $rid --self-contained true -p:PublishReadyToRun=true -o $destino -nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "Falló la publicación para $rid" }
    Copy-LicenciaDeDotnet $destino $rid
}

if ((Get-CommitSinCambios) -ne $commit) { throw 'El commit cambió mientras se publicaba. Vuelva a armar el instalador.' }

# Se instala una sola de las dos versiones: se anuncia la que más ocupa.
$espacio = 'win-x64', 'win-x86' |
    ForEach-Object { (Get-ChildItem (Join-Path $publicado $_) -Recurse -File | Measure-Object Length -Sum).Sum } |
    Sort-Object -Descending | Select-Object -First 1

$programa = (Get-Item (Join-Path $publicado 'win-x64\Treoven.exe')).VersionInfo
& $iscc "/DVersion=$version" "/DTitular=$($programa.CompanyName)" "/DDerechos=$($programa.LegalCopyright)" "/DEspacio=$espacio" (Join-Path $PSScriptRoot 'Treoven.iss')
if ($LASTEXITCODE -ne 0) { throw 'Falló Inno Setup' }
$conVersion = Join-Path $raiz "artefactos\instalador\Treoven-Instalador-$version.exe"
# El botón de descarga del README apunta a este nombre, igual en todas las versiones.
Copy-Item $conVersion (Join-Path $raiz 'artefactos\instalador\Treoven-Instalador.exe') -Force
"Commit: $commit"
Get-Item $conVersion |
    Select-Object Name, Length, @{ Name = 'SHA256'; Expression = { (Get-FileHash $_.FullName -Algorithm SHA256).Hash } } |
    Format-List
