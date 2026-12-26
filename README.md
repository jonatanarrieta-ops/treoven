<p align="center">
  <img src="src/Treoven.Desktop/Tema/Treoven.png" alt="Logo de Treoven" width="112">
</p>

<h1 align="center">Treoven</h1>

<p align="center"><b>El cuaderno de la tienda, pero que hace las cuentas.</b></p>

<p align="center">
  <a href="https://github.com/jonatanarrieta-ops/ledger/releases/latest/download/Treoven-Instalador.exe"><img src="https://img.shields.io/badge/Descargar-Treoven%20para%20Windows-0f7490?style=for-the-badge" alt="Descargar Treoven para Windows"></a>
</p>

Usted anota la venta y Treoven hace el resto: descuenta la mercancía, le suma la deuda al cliente si fue fiada y la mete en
la cuenta de la caja. Al final del mes le dice cuánto ganó de verdad, ya sin lo que costó la mercancía ni los gastos.

Funciona en el computador de la tienda, así se caiga el internet. Es gratis, no pide crear una cuenta y cada negocio le pone
su nombre, su logo y sus colores.

![Pantalla de inicio de una tienda de ejemplo](docs/imagenes/inicio.png)

## Descargar

El [botón de arriba](https://github.com/jonatanarrieta-ops/ledger/releases/latest/download/Treoven-Instalador.exe) baja
siempre la última versión. Sirve en Windows 10 (1607 o posterior) y Windows 11, y no hay que instalar nada más. Ábralo cuando
termine de bajar y siga los pasos.

Dos cosas antes de instalar:

- El instalador no está firmado con un certificado pago. Si sale "Windows protegió su PC", toque **Más información** y después
  **Ejecutar de todas formas**.
- Algunos equipos con Windows 11 lo bloquean del todo, por el Control inteligente de aplicaciones.
  [Revíselo primero](docs/guia-de-instalacion.md#antes-de-instalar-en-windows-11).

La [guía de instalación](docs/guia-de-instalacion.md) explica todo con calma. Las versiones anteriores están en
[Releases](https://github.com/jonatanarrieta-ops/ledger/releases).

## Qué trae

| Módulo | |
|---|---|
| Inicio | Lo vendido hoy, la ganancia del mes, lo que le deben, la plata en caja y lo que se está acabando |
| Vender | Los productos con su foto. Se vende de contado o fiado, y se cobra con F12 |
| Ventas | Todas las ventas por día. Desde aquí se registran abonos y se anula lo que salió mal |
| Clientes | Cuánto debe cada uno, cuándo quedó de pagar y quién lleva más de 30 días sin abonar |
| Productos | Existencias, costo, ganancia y el historial de cada producto |
| Compras | La mercancía que llega. El envío se reparte en el costo de cada producto |
| Gastos | Arriendo, luz, bolsas… y avisa si falta registrar alguno de los fijos del mes |
| Caja | Se abre, se cierra contando los billetes y dice si cuadra, sobra o falta |
| Balance | De lo que se vendió a lo que quedó, comparado con el periodo anterior |

También saca recibos en PDF para mandar por mensaje o imprimir, pide contraseña al entrar y hace un respaldo cada día.

**No hace factura electrónica ni tiquete POS electrónico.** Los recibos son internos.

## Cómo se ve

| | |
|---|---|
| ![Vender](docs/imagenes/vender.png) Vender | ![Ventas](docs/imagenes/ventas.png) Ventas |
| ![Clientes](docs/imagenes/clientes.png) Clientes | ![Productos](docs/imagenes/productos.png) Productos |
| ![Caja](docs/imagenes/caja.png) Caja | ![Cerrar caja](docs/imagenes/cerrar-caja.png) Cerrar caja |

![Balance](docs/imagenes/balance.png)

La tienda, los clientes y las cifras son inventados.

## Sus datos

Todo queda en `%LOCALAPPDATA%\Treoven`: la base de datos, las fotos, los respaldos y los recibos. Desinstalar o actualizar el
programa no los borra, y Treoven no le envía nada a nadie.

Los archivos no están cifrados y los respaldos quedan en el mismo computador. Guarde una copia por fuera cada semana, desde
**Ajustes**, **Respaldos**.

## Para desarrolladores

Está hecho en C# con .NET 10 y WPF, y guarda en SQLite con Entity Framework Core. Para compilarlo hace falta Windows y el
[SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/jonatanarrieta-ops/ledger.git treoven
cd treoven
dotnet build Treoven.slnx
dotnet test --solution Treoven.slnx
```

Si ya usa Treoven en ese computador, ábralo con otra carpeta de datos para no tocar los suyos:

```powershell
$env:TREOVEN_CARPETA_DATOS = "C:\temp\treoven-pruebas"
dotnet run --project src/Treoven.Desktop
```

### Cómo está organizado

```mermaid
flowchart TD
    Desktop["<b>Desktop</b><br>Ventanas y ViewModels"]
    Infrastructure["<b>Infrastructure</b><br>SQLite, PDF, fotos, respaldos"]
    Application["<b>Application</b><br>Casos de uso"]
    Domain["<b>Domain</b><br>Reglas del negocio"]

    Desktop --> Application
    Desktop --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

`Domain` no depende de nadie: ni de WPF, ni de la base de datos, ni de ninguna biblioteca. Dentro de cada proyecto, las
carpetas llevan el nombre de los módulos (`Ventas`, `Caja`, `Compras`…), y cada uno tiene su proyecto de pruebas en `tests/`.

Si va a cambiar algo, tenga en cuenta:

- El stock no se edita directo. Cambia con un movimiento de inventario, y nunca queda negativo.
- Una venta se guarda completa o no se guarda: cobro, cliente, stock y movimientos van en la misma transacción.
- Las ventas, las compras y los abonos no se borran, se anulan con su motivo.
- Las advertencias del compilador detienen la compilación.
- La base de la 1.0.0 tiene que poder abrirse siempre. Cada cambio del modelo es una migración nueva.

Usa [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet), [WPF-UI](https://github.com/lepoco/wpfui),
[PDFsharp y MigraDoc](https://github.com/empira/PDFsharp), [Serilog](https://serilog.net/),
[xUnit](https://github.com/xunit/xunit) y [Shouldly](https://github.com/shouldly/shouldly). Las letras son
[IBM Plex](https://github.com/IBM/plex) y [Bricolage Grotesque](https://github.com/ateliertriay/bricolage). Lo que hace el
programa, regla por regla, está en los [requisitos funcionales](docs/requisitos-funcionales.md).

### Publicar una versión

1. Cambie la versión en `Directory.Build.props` y confirme los cambios en Git.
2. Con [Inno Setup](https://jrsoftware.org/isinfo.php) 6.6 o posterior, corra `.\instalador\crear-instalador.ps1`.
3. Cree un Release en GitHub con la etiqueta `v<versión>` y adjunte `artefactos\instalador\Treoven-Instalador.exe`. No le
   cambie el nombre: el botón de descarga apunta a él.

El autor y el contacto están en `Directory.Build.props`, `LICENSE`, `licencias/CONDICIONES-DE-USO.txt`, la guía y este
archivo. Una prueba avisa si las condiciones, `LICENSE` y el programa no coinciden.

## Lo que sigue

Respaldos más livianos y fuera del computador, código de barras, tallas y colores, cambios y devoluciones, e impresora
térmica. No hay fechas.

Si algo le falla o tiene una idea, escriba a [jonatanarrietaescobar@gmail.com](mailto:jonatanarrietaescobar@gmail.com). No
mande respaldos: llevan los datos de sus clientes.

## Licencia

[MIT](LICENSE) © 2026 Jonatan David Arrieta Escobar. Puede usarlo, cambiarlo y repartirlo si conserva el nombre del autor y
el texto de la licencia. Las bibliotecas y las letras tienen la suya, en los
[avisos de terceros](licencias/AVISOS-DE-TERCEROS.txt).
