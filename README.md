<p align="center">
  <img src="src/Treoven.Desktop/Tema/Treoven.png" alt="Logo de Treoven" width="112">
</p>

<h1 align="center">Treoven</h1>

<p align="center">
  Ventas, fiado, inventario y caja para tiendas pequeñas.<br>
  Programa de escritorio para Windows, gratuito, de código abierto y sin internet.
</p>

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-0f7490" alt="Licencia MIT"></a>
  <img src="https://img.shields.io/badge/versi%C3%B3n-1.0.0-0f7490" alt="Versión 1.0.0">
  <img src="https://img.shields.io/badge/.NET-10-512bd4" alt=".NET 10">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-262b33" alt="Windows 10 y 11">
</p>

![Inicio: lo vendido hoy, la ganancia del mes, lo que deben los clientes y la plata en caja](docs/imagenes/inicio.png)

Treoven reemplaza el cuaderno de una tienda local: qué se vendió, quién debe, qué se está acabando, cuánta plata debe
haber en el cajón y cuánto quedó de ganancia. Todo se guarda en el computador del negocio, sin cuentas, servidores ni
mensualidades. Cada tienda le pone su nombre, su logo y sus colores.

> [!IMPORTANT]
> Treoven no hace factura electrónica ni tiquete POS electrónico. Sus recibos son internos.

## Contenido

- [Qué hace](#qué-hace)
- [Capturas](#capturas)
- [Instalar en una tienda](#instalar-en-una-tienda)
- [Compilar y ejecutar](#compilar-y-ejecutar)
- [Arquitectura](#arquitectura)
- [Pruebas y calidad](#pruebas-y-calidad)
- [Datos, respaldos y privacidad](#datos-respaldos-y-privacidad)
- [Crear el instalador](#crear-el-instalador)
- [Limitaciones y lo que sigue](#limitaciones-y-lo-que-sigue)
- [Documentación](#documentación)
- [Licencia y autor](#licencia-y-autor)

## Qué hace

| Módulo | Para qué sirve |
|---|---|
| **Inicio** | Lo vendido hoy, la ganancia del mes, lo que falta por cobrar, la plata en caja y lo que hay que reponer |
| **Vender** | Vitrina con fotos, venta de contado o a crédito y varios métodos de pago. Con F2 se busca y con F12 se cobra |
| **Ventas** | Historial por día, abonos, correcciones y anulaciones que devuelven la mercancía al inventario |
| **Clientes** | Cuánto debe cada uno, cuándo quedó de pagar y quiénes llevan más de 30 días sin abonar |
| **Productos** | Existencias, costo, ganancia, mínimo para reponer e historial de movimientos (kardex) |
| **Compras** | Mercancía que llega, con envío e impuestos repartidos en el costo de cada producto |
| **Gastos** | Fijos y variables, con aviso de los fijos que faltan por registrar este mes |
| **Caja** | Apertura, entradas y salidas de efectivo, y cierre contando billetes y monedas |
| **Balance** | De lo que se vendió a lo que se ganó, comparado con el periodo anterior |
| **Ajustes** | Datos del negocio, seis paletas de color, listas, contraseña y respaldos |

Además:

- Recibos en PDF, en tirilla para enviar por mensaje o en media carta para imprimir.
- Acceso con contraseña y código de recuperación.
- Respaldo automático cada día, y restauración desde el mismo programa.
- Un asistente que deja la tienda lista la primera vez.

El detalle, requisito por requisito, está en [docs/requisitos-funcionales.md](docs/requisitos-funcionales.md).

## Capturas

La tienda, los clientes y las cifras de las imágenes son inventados.

| | |
|---|---|
| ![Vender](docs/imagenes/vender.png)<br>**Vender:** la vitrina y la venta en curso | ![Ventas](docs/imagenes/ventas.png)<br>**Ventas:** por día, con sus abonos al lado |
| ![Clientes](docs/imagenes/clientes.png)<br>**Clientes:** quién debe y cuánto ha pagado | ![Productos](docs/imagenes/productos.png)<br>**Productos:** existencias, ganancia y avisos |
| ![Caja](docs/imagenes/caja.png)<br>**Caja:** lo que debe haber en el cajón | ![Cerrar caja](docs/imagenes/cerrar-caja.png)<br>**Cerrar caja:** contar y ver si cuadra |

![Balance: el camino de las ventas a la ganancia del mes](docs/imagenes/balance.png)

## Instalar en una tienda

Hace falta Windows 10 (versión 1607 o posterior) o Windows 11. No necesita internet ni instalar nada más.

1. Consiga `Treoven-Instalador-1.0.0.exe`. Todavía no hay una descarga publicada: se genera desde el código, como se
   explica en [Crear el instalador](#crear-el-instalador).
2. Siga la [guía de instalación](docs/guia-de-instalacion.md), escrita para quien atiende la tienda. También explica cómo
   guardar respaldos en una USB, cuidar los datos de los clientes y qué hacer si algo falla.

> [!WARNING]
> El programa no tiene firma digital. En Windows 11, el **Control inteligente de aplicaciones** puede bloquearlo si está
> activado. [Cómo revisarlo antes de instalar](docs/guia-de-instalacion.md#antes-de-instalar-en-windows-11).

## Compilar y ejecutar

Requisitos: Windows, Git y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) (10.0.404 o una versión
posterior de .NET 10).

```powershell
git clone https://github.com/jonatanarrieta-ops/ledger.git treoven
cd treoven
dotnet build Treoven.slnx
```

Para probar sin tocar los datos reales de ese computador, indique otra carpeta antes de abrirlo:

```powershell
$env:TREOVEN_CARPETA_DATOS = "C:\temp\treoven-pruebas"
dotnet run --project src/Treoven.Desktop
```

La base de datos se crea sola la primera vez. No hay que instalar ni configurar un motor de base de datos.

## Arquitectura

Cuatro proyectos en capas. Las reglas del negocio no conocen la pantalla ni la base de datos, así que se prueban solas.

```mermaid
flowchart TD
    Desktop["<b>Desktop</b><br>Ventanas y ViewModels (WPF)"]
    Infrastructure["<b>Infrastructure</b><br>SQLite, PDF, fotos y respaldos"]
    Application["<b>Application</b><br>Casos de uso y contratos"]
    Domain["<b>Domain</b><br>Entidades y reglas"]

    Desktop --> Application
    Desktop --> Infrastructure
    Infrastructure --> Application
    Application --> Domain
```

| Proyecto | Responsabilidad | Depende de |
|---|---|---|
| `Treoven.Domain` | Ventas, abonos, costo promedio, caja y demás reglas. Sin bibliotecas externas | Nada |
| `Treoven.Application` | Qué se puede hacer (vender, comprar, cerrar caja) y qué necesita de afuera, como interfaces | Domain |
| `Treoven.Infrastructure` | Cómo se guarda: Entity Framework Core sobre SQLite, PDF, imágenes, contraseñas y respaldos | Application |
| `Treoven.Desktop` | Lo que se ve, con MVVM, y el arranque que une las piezas | Application e Infrastructure |

Reglas que sostienen el diseño:

- **El inventario solo cambia con movimientos.** El stock nunca se edita directo ni queda negativo.
- **Todo o nada.** Una venta guarda juntos el cobro, el cliente, el stock y sus movimientos.
- **Lo registrado no se borra, se anula.** Las ventas, las compras y los abonos anulados quedan con su historia.
- **El dinero se calcula exacto,** hasta el centavo.

### Estructura del repositorio

```text
├── src/
│   ├── Treoven.Domain/
│   ├── Treoven.Application/
│   ├── Treoven.Infrastructure/
│   └── Treoven.Desktop/
├── tests/               Un proyecto de pruebas por cada capa
├── docs/                Requisitos, guía de instalación e imágenes
├── instalador/          Script de Inno Setup y el que lo compila
├── licencias/           Condiciones de uso y avisos de terceros
├── Directory.Build.props      Versión, autor y opciones comunes
├── Directory.Packages.props   Versiones de todas las bibliotecas
└── Treoven.slnx
```

Dentro de cada proyecto, las carpetas siguen los módulos de la tienda: `Ventas`, `Caja`, `Productos`, `Compras`…

### Tecnologías

| Uso | Tecnología |
|---|---|
| Lenguaje y plataforma | C# sobre .NET 10 |
| Interfaz | WPF con [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) y [WPF-UI](https://github.com/lepoco/wpfui) |
| Base de datos | SQLite embebida, con Entity Framework Core y migraciones |
| Documentos PDF | [PDFsharp y MigraDoc](https://github.com/empira/PDFsharp) |
| Registro de errores | [Serilog](https://serilog.net/), un archivo por día |
| Pruebas | [xUnit v3](https://github.com/xunit/xunit) y [Shouldly](https://github.com/shouldly/shouldly) |
| Instalador | [Inno Setup](https://jrsoftware.org/isinfo.php) |
| Tipografías | [IBM Plex](https://github.com/IBM/plex) y [Bricolage Grotesque](https://github.com/ateliertriay/bricolage) |

## Pruebas y calidad

```powershell
dotnet test --solution Treoven.slnx
```

Son más de 2.800 pruebas automáticas: reglas, casos de uso, base de datos, PDF, respaldos y ventanas. Entre otras cosas,
comprueban que los datos guardados por la 1.0.0 se puedan seguir abriendo y que las paletas tengan contraste suficiente
para leer bien.

Las advertencias del compilador se tratan como errores y el estilo del `.editorconfig` se revisa al compilar.

## Datos, respaldos y privacidad

Los datos se guardan en `%LOCALAPPDATA%\Treoven`, fuera de la carpeta del programa, para que actualizar o desinstalar no
los toque.

| Archivo o carpeta | Contenido |
|---|---|
| `treoven.db` | La base de datos |
| `imagenes` | Fotos de los productos y logo del negocio |
| `respaldos` | Copias automáticas y las que se hacen antes de restaurar o actualizar |
| `recibos` | Recibos en PDF, que se pueden volver a crear |
| `logs` | Registro de errores |

- **Nada sale del computador.** Treoven no envía datos ni estadísticas y no busca actualizaciones.
- **Los datos no están cifrados.** La contraseña impide abrir el programa, pero no protege los archivos.
- **Los respaldos automáticos quedan en el mismo disco.** Conviene guardar uno por semana en una USB.
- **La tienda responde por los datos de sus clientes.** La guía explica
  [cómo pedir permiso y cómo borrarlos](docs/guia-de-instalacion.md#los-datos-de-sus-clientes).

## Crear el instalador

Necesita Inno Setup 6.6 o posterior y no tener cambios sin confirmar en Git.

```powershell
.\instalador\crear-instalador.ps1
```

Deja `Treoven-Instalador-<versión>.exe` en `artefactos\instalador\` y muestra su tamaño y su SHA-256.

**Para sacar otra versión o una copia propia,** la versión, el autor y el contacto se cambian en `Directory.Build.props`,
`licencias/CONDICIONES-DE-USO.txt` y la guía de instalación. El autor también está en `LICENSE`, y todo eso, en este
archivo. Si las condiciones, `LICENSE` y el programa no coinciden, falla una prueba.

## Limitaciones y lo que sigue

La 1.0.0 es para un computador y una caja. Todavía no se ha probado en un equipo real con Windows 10.

Previsto para más adelante, sin fecha:

- Respaldos más livianos, con frecuencia a elección de la tienda.
- Lector de código de barras y etiquetas.
- Tallas y colores.
- Cambios y devoluciones parciales.
- Impresora térmica.
- Copia en la nube.

## Documentación

| Documento | Para quién |
|---|---|
| [Guía de instalación](docs/guia-de-instalacion.md) | Quien instala o usa Treoven en la tienda |
| [Requisitos funcionales](docs/requisitos-funcionales.md) | Quien quiere saber exactamente qué hace |
| [Condiciones de uso](licencias/CONDICIONES-DE-USO.txt) | Quien lo va a usar en su negocio |
| [Avisos de terceros](licencias/AVISOS-DE-TERCEROS.txt) | Quien lo va a repartir o modificar |

¿Encontró un error o tiene una idea? Escriba al correo de abajo con lo que estaba haciendo y lo que decía el mensaje. No
envíe respaldos: llevan los datos de los clientes de la tienda.

## Licencia y autor

© 2026 **Jonatan David Arrieta Escobar** · [jonatanarrietaescobar@gmail.com](mailto:jonatanarrietaescobar@gmail.com)

Treoven se distribuye con la [licencia MIT](LICENSE): cualquiera puede usarlo, cambiarlo y repartirlo si conserva el nombre
del autor y el texto de la licencia. Las bibliotecas y las tipografías de otros autores conservan la suya; las dos familias
tipográficas usan la SIL Open Font License 1.1.
