# Ivranoq

Programa de escritorio para que una tienda pequeña lleve su registro de ventas, inventario, fiado y caja. Funciona 100 % en
el equipo del negocio: no necesita servidores ni conexión a internet. No hace factura electrónica ni tiquete POS electrónico.

## Qué hace

Ventas con recibo en PDF, inventario con kardex, compras, gastos, cartera de clientes, caja diaria con cierre en PDF,
balance, respaldos y acceso con contraseña. Cada negocio le pone su nombre, su logo (o sus iniciales) y una de seis
paletas de color; un asistente guía el primer uso. El detalle está en
[docs/requisitos-funcionales.md](docs/requisitos-funcionales.md).

Para instalarlo en una tienda, siga la [guía de instalación](docs/guia-de-instalacion.md).

## Tecnologías

| Uso | Tecnología |
|---|---|
| Lenguaje y plataforma | C# sobre .NET 10 |
| Interfaz | WPF con MVVM ([CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)) y [WPF-UI](https://github.com/lepoco/wpfui) |
| Base de datos | SQLite embebida, con Entity Framework Core y migraciones |
| Documentos PDF | [PDFsharp y MigraDoc](https://github.com/empira/PDFsharp) |
| Registro de errores | [Serilog](https://serilog.net/) en archivos diarios |
| Pruebas | xUnit v3 sobre Microsoft Testing Platform y [Shouldly](https://github.com/shouldly/shouldly) |
| Instalador | Inno Setup 6.6 o posterior |

El programa lleva embebidas las tipografías [IBM Plex](https://github.com/IBM/plex) Sans y Mono, bajo la licencia
[SIL Open Font License 1.1](src/Ivranoq.Desktop/Tema/Fuentes/LICENCIA-IBM-Plex.txt), y
[Bricolage Grotesque](https://github.com/ateliertriay/bricolage), bajo la
[misma licencia](src/Ivranoq.Desktop/Tema/Fuentes/LICENCIA-Bricolage-Grotesque.txt). Los avisos de todas las bibliotecas
están en [licencias/AVISOS-DE-TERCEROS.txt](licencias/AVISOS-DE-TERCEROS.txt) y se instalan con el programa, en la
carpeta `licencias`.

## Condiciones de uso

© 2026 Jonatan David Arrieta Escobar. Todos los derechos reservados. El instalador pide aceptar las
[condiciones de uso](licencias/CONDICIONES-DE-USO.txt), que quedan en la carpeta `licencias` del programa. Las partes de
otros autores conservan su propia licencia.

## Compilar y probar

Requisito: [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) en Windows.

```powershell
dotnet tool restore
dotnet build Ivranoq.slnx
dotnet test --solution Ivranoq.slnx
dotnet run --project src/Ivranoq.Desktop
```

Para crear el instalador (requiere Inno Setup 6.6 o posterior y no tener cambios sin confirmar en Git):
`.\instalador\crear-instalador.ps1`. Deja en `artefactos\instalador\` el archivo `Ivranoq-Instalador-<versión>.exe` y muestra
su tamaño y su SHA-256. La versión se cambia en `Directory.Build.props`. El titular de los derechos también, y además en
`licencias/CONDICIONES-DE-USO.txt` y en este archivo.

## Datos

Los datos se guardan en `%LOCALAPPDATA%\Ivranoq`, fuera de la carpeta del programa, para que reinstalar o actualizar no
los toque: la base `ivranoq.db`, las imágenes, los recibos, los respaldos y los registros.

Para probar sin tocar los datos reales, se abre el programa con otra carpeta mediante la variable
`IVRANOQ_CARPETA_DATOS`:

```powershell
$env:IVRANOQ_CARPETA_DATOS = "C:\temp\ivranoq-pruebas"; dotnet run --project src/Ivranoq.Desktop
```
