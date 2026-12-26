<p align="center">
  <img src="docs/imagenes/portada.png" alt="Treoven: el cuaderno de la tienda, pero que hace las cuentas">
</p>

<p align="center">
  <a href="https://github.com/jonatanarrieta-ops/treoven/releases/latest/download/Treoven-Instalador.exe"><img src="https://img.shields.io/badge/Descargar-Treoven%20para%20Windows-0e7490?style=for-the-badge" alt="Descargar Treoven para Windows"></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/versi%C3%B3n-1.0.0-262b33" alt="Versión 1.0.0">
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-262b33" alt="Windows 10 y 11">
  <img src="https://img.shields.io/badge/.NET-10-262b33" alt=".NET 10">
  <a href="LICENSE"><img src="https://img.shields.io/badge/licencia-MIT-262b33" alt="Licencia MIT"></a>
</p>

<p align="center">
  <a href="#funciones">Funciones</a> ·
  <a href="#instalación">Instalación</a> ·
  <a href="#preguntas-frecuentes">Preguntas</a> ·
  <a href="#arquitectura">Arquitectura</a> ·
  <a href="#estructura-del-repositorio">Estructura</a> ·
  <a href="#desarrollo">Desarrollo</a> ·
  <a href="#documentación">Documentación</a>
</p>

Treoven es un programa de escritorio para llevar una tienda local de ropa, calzado o lo que venda. Usted anota la venta y él
descuenta la mercancía, le suma la deuda al cliente si fue fiada y la mete en la cuenta de la caja. Al final del mes le dice
cuánto ganó de verdad, ya sin lo que costó la mercancía ni los gastos.

Funciona en el equipo de la tienda, sin internet, sin crear cuentas y sin pagar mensualidad.

![Inicio: lo vendido hoy, la ganancia del mes, lo que deben los clientes, la plata en caja y lo que hay que reponer](docs/imagenes/inicio.png)

<sub>La tienda, los clientes y las cifras de todas las imágenes son inventados.</sub>

## ¿Por qué existe?

Muchas tiendas de barrio llevan las cuentas en un cuaderno. Sirve para saber qué se vendió, pero no para responder rápido las
preguntas que importan: quién me debe y desde cuándo, qué se está acabando, si la plata del cajón está completa y si este mes
gané o solo moví plata.

Los programas que lo resuelven suelen cobrar cada mes, pedir internet o estar pensados para empresas con contador. Treoven
usa las palabras de la tienda, abre en un equipo modesto y es de quien lo instala.

## Funciones

### Vender

![Vender: los productos con su foto y la venta en curso a la derecha](docs/imagenes/vender.png)

- Vitrina con foto, precio y unidades disponibles. Se busca por nombre o código, y se filtra por categoría.
- El precio se puede cambiar en cada venta, para hacer una rebaja.
- Se cobra en efectivo, Nequi, Daviplata, transferencia, tarjeta o el método que la tienda agregue.
- Cada venta guarda por dónde se hizo (tienda, WhatsApp, redes) y, si hubo, la comisión.
- No deja vender más unidades de las que hay.

### Fiar y cobrar

![Clientes: cuánto debe cada uno, cuánto ha pagado y desde cuándo no abona](docs/imagenes/clientes.png)

- Venta a crédito con abono inicial y fecha acordada de pago.
- Una tarjeta por cliente con lo que debe, lo que ha pagado y sus compras.
- Aviso de quienes llevan más de 30 días sin abonar.
- Un abono mal registrado se anula con su motivo. La historia no se pierde.

<details>
<summary>Ver una venta fiada y el detalle con sus abonos</summary>

![Vender a crédito, con abono inicial y fecha acordada](docs/imagenes/fiar.png)
![Ventas por día, con los abonos de la venta elegida](docs/imagenes/ventas.png)

</details>

### Inventario y compras

![Productos: existencias, ganancia y avisos de lo que hay que reponer](docs/imagenes/productos.png)

- Avisos de lo que se está acabando, lo que lleva 60 días sin venderse y lo que deja menos del 25 % de ganancia.
- El historial de cada producto dice qué entró, qué salió, cuándo y por qué.
- Las compras suben las existencias y recalculan el costo. El envío se reparte entre los productos que llegaron.
- Daños, pérdidas y conteos se corrigen con un ajuste que también queda anotado.

<details>
<summary>Ver el historial de un producto y una compra nueva</summary>

![Historial de movimientos de un producto](docs/imagenes/movimientos.png)
![Registrar una compra con el envío repartido](docs/imagenes/nueva-compra.png)

</details>

### Caja

![Cerrar caja: se cuentan los billetes y monedas y el programa dice si cuadra](docs/imagenes/cerrar-caja.png)

- Se abre con la plata para empezar y se cierra contando billetes y monedas.
- Dice si cuadra, sobra o falta. Si no cuadra, pide una nota.
- Las ventas, los abonos y los gastos en efectivo entran solos en la cuenta. Lo pagado por Nequi o transferencia va aparte.
- El cierre se puede guardar en PDF, y los días anteriores quedan para consultar.

<details>
<summary>Ver la caja durante el día</summary>

![Caja abierta: lo que debe haber y cada movimiento con su hora](docs/imagenes/caja.png)

</details>

### Gastos y balance

![Balance: de lo que se vendió a lo que quedó](docs/imagenes/balance.png)

- El balance baja paso a paso de las ventas a lo que quedó, y lo compara con el periodo anterior.
- Muestra qué se vendió, cómo le pagaron y por dónde.
- Los gastos fijos que faltan este mes aparecen como recordatorio, con el valor del mes pasado.

<details>
<summary>Ver los gastos del mes</summary>

![Gastos fijos y variables, con los que faltan por registrar](docs/imagenes/gastos.png)

</details>

### Recibos

<img src="docs/imagenes/recibo.png" alt="Recibo de una venta a crédito, en tirilla" width="300" align="right">

Cada venta y cada abono tienen su recibo en PDF, con el logo y los datos del negocio.

- En **tirilla**, para mandarlo por mensaje, o en **media carta**, para imprimirlo.
- Se copia con un botón y se pega en el chat del cliente.
- Si la venta fue fiada, dice cuánto abonó, cuánto queda debiendo y para cuándo.
- Se puede volver a sacar cuando haga falta. Si la venta se anuló, sale marcado.

Son recibos internos. **Treoven no hace factura electrónica ni tiquete POS electrónico.**

<br clear="right">

### A la medida de cada tienda

<img src="docs/imagenes/asistente.png" alt="El asistente de la primera vez, en el paso del nombre del negocio" width="640">

- La primera vez, un asistente pide el nombre, la contraseña, el logo, los colores, el tipo de tienda y los datos del recibo.
- Hay seis paletas de color, todas probadas para que se lean bien. Se cambian al instante.
- Las categorías, los métodos de pago y los canales de venta los define la tienda.

### Seguridad y respaldos

![Respaldos: el automático de cada día y los botones para guardar o restaurar](docs/imagenes/respaldos.png)

- Contraseña para entrar y un código de recuperación por si se olvida.
- Un respaldo automático al día. Quedan los de los últimos 7 días, 4 semanas y 12 meses.
- Cada respaldo se revisa al crearlo. Si no pasa, se descarta y se conservan los anteriores.
- Copia a una USB o a la carpeta que elija, y restauración desde el mismo programa.

### Atajos

| Tecla | Dónde | Qué hace |
|---|---|---|
| <kbd>F2</kbd> | Casi todas las pantallas | Va al buscador |
| <kbd>F12</kbd> | Vender | Cobra |
| <kbd>Enter</kbd> | Buscador de Vender | Agrega el producto del código exacto, o el único que quede |
| <kbd>↑</kbd> <kbd>↓</kbd> | Cerrar caja | Suma o quita un billete |
| <kbd>Esc</kbd> | Ventanas pequeñas | Cierra, y pregunta si se perdería algo importante |

## Cómo hace las cuentas

Un programa de cuentas tiene que poder explicar sus números. Estos son los principales:

| Cifra | Cómo sale |
|---|---|
| **Costo de un producto** | (unidades que había × su costo + unidades que llegan × el suyo) ÷ total de unidades |
| **Envío de una compra** | Se reparte según el valor de cada producto y se suma a su costo |
| **Ganancia de un producto** | (precio de venta − costo) ÷ precio de venta |
| **Lo que debe un cliente** | Total de sus ventas − abonos vigentes |
| **Lo que debe haber en caja** | Plata para empezar + ventas y abonos en efectivo − gastos pagados con la caja + lo que se metió − lo que se sacó |
| **Lo que quedó del mes** | Ventas − comisiones − costo de lo vendido − gastos |

Por ejemplo, si hay 4 camisetas de $ 18.000 y llegan 6 de $ 20.000, cada una pasa a costar (72.000 + 120.000) ÷ 10 =
**$ 19.200**.

Comprar mercancía no baja la ganancia: esa plata sigue en la tienda, convertida en inventario. Se descuenta cuando se vende.

## Instalación

### Requisitos

| | |
|---|---|
| Sistema | Windows 10 (1607 o posterior) o Windows 11, de 64 o 32 bits |
| Internet | Solo para descargar el instalador |
| Otros programas | Ninguno. El instalador trae lo que necesita |

### Pasos

1. Descargue [Treoven-Instalador.exe](https://github.com/jonatanarrieta-ops/treoven/releases/latest/download/Treoven-Instalador.exe).
   El enlace baja siempre la última versión.
2. Ábralo, acepte la licencia y siga los pasos.
3. Complete el asistente. Anote en papel el código de recuperación: se muestra una sola vez.

> [!WARNING]
> El instalador no está firmado con un certificado pago. Si sale "Windows protegió su PC", toque **Más información** y luego
> **Ejecutar de todas formas**. En algunos equipos con Windows 11, el Control inteligente de aplicaciones lo bloquea del todo:
> [revíselo antes de instalar](docs/guia-de-instalacion.md#antes-de-instalar-en-windows-11).

Para actualizar, instale la versión nueva encima. Los datos se conservan, también si lo desinstala. La
[guía de instalación](docs/guia-de-instalacion.md) lo explica con detalle, y las versiones anteriores están en
[Releases](https://github.com/jonatanarrieta-ops/treoven/releases).

### Dónde quedan los datos

En `%LOCALAPPDATA%\Treoven`, aparte del programa:

| Archivo o carpeta | Contenido |
|---|---|
| `treoven.db` | Ventas, clientes, productos y todo lo demás, en una base SQLite |
| `imagenes\` | Las fotos de los productos y el logo |
| `respaldos\` | Los respaldos hechos en ese equipo |
| `recibos\` | Los recibos en PDF, que se pueden volver a sacar |
| `logs\` | El registro de errores, un archivo por día |

## Preguntas frecuentes

<details>
<summary><b>¿Se envía algo por internet?</b></summary>

No. Treoven no se conecta: no manda datos ni estadísticas y tampoco busca actualizaciones.
</details>

<details>
<summary><b>¿Qué pasa si se daña el equipo?</b></summary>

Los respaldos automáticos quedan en el mismo disco, así que se perderían con él. Por eso conviene guardar una copia por fuera
cada semana, en **Ajustes**, **Respaldos**. Con esa copia se recupera todo en otro equipo.
</details>

<details>
<summary><b>¿Y si olvido la contraseña?</b></summary>

Se entra con el código de recuperación y se crea otra. Si se pierden los dos, no hay forma de entrar. No existe una contraseña
maestra.
</details>

<details>
<summary><b>¿Los datos están cifrados?</b></summary>

No. La contraseña impide abrir el programa, pero no protege los archivos. Póngale contraseña a la cuenta de Windows y guarde
bien las copias.
</details>

<details>
<summary><b>¿Puedo usarlo en dos equipos a la vez?</b></summary>

No. Cada equipo tiene sus propios datos. Se pueden pasar de uno a otro con un respaldo.
</details>

<details>
<summary><b>¿Sirve para tallas, código de barras o varios vendedores?</b></summary>

La 1.0 no maneja nada de eso. Tampoco cambios parciales, descuentos por promoción ni cuentas por pagar a proveedores.
</details>

<details>
<summary><b>¿Puedo modificarlo o usarlo en mi negocio?</b></summary>

Sí, las dos cosas y sin pagar. La licencia MIT solo pide conservar el nombre del autor y el texto de la licencia.
</details>

## Arquitectura

Cuatro proyectos en capas. Las dependencias van hacia adentro: las reglas del negocio no saben que existen WPF, SQLite o los
PDF.

```mermaid
flowchart TD
    Desktop["<b>Desktop</b><br>Ventanas, páginas y ViewModels"]
    Infrastructure["<b>Infrastructure</b><br>SQLite, PDF, fotos, respaldos"]
    Application["<b>Application</b><br>Casos de uso e interfaces"]
    Domain["<b>Domain</b><br>Entidades y reglas"]

    Desktop --> Application
    Desktop -->|solo al arrancar| Infrastructure
    Infrastructure -->|implementa las interfaces| Application
    Application --> Domain
```

| Capa | Qué contiene | Qué no puede hacer |
|---|---|---|
| **Domain** | `Venta`, `Compra`, `Producto`, `CajaDiaria`, `Money`… y sus reglas | Usar bibliotecas externas |
| **Application** | Un servicio por módulo (`ServicioDeVentas`, `ServicioDeCaja`…) y las interfaces de lo que necesita | Saber cómo se guarda o se muestra algo |
| **Infrastructure** | Repositorios y consultas de EF Core, documentos PDF, imágenes, contraseñas y respaldos | Decidir reglas del negocio |
| **Desktop** | La interfaz con MVVM, el tema y el arranque | Hacer cuentas que le tocan al dominio |

### Qué pasa al cobrar

```mermaid
sequenceDiagram
    actor T as Tienda
    participant V as Vender (Desktop)
    participant S as ServicioDeVentas
    participant D as Venta (Domain)
    participant R as VentaRepository
    participant B as SQLite

    T->>V: F12
    V->>S: RegistrarAsync(NuevaVenta)
    S->>R: Lee canal, método, cliente y productos
    S->>D: Venta.Registrar(...)
    D->>D: Revisa existencias, precios y abono
    alt Algo no cumple
        D-->>V: Resultado con el motivo
        V-->>T: Aviso, sin guardar nada
    else Todo bien
        D-->>S: Venta y movimientos de inventario
        S->>R: RegistrarAsync
        R->>B: Una sola transacción
        V-->>T: Venta cobrada y opción de recibo
    end
```

Los errores esperados, como vender más de lo que hay, vuelven como un `Resultado` con su mensaje. Las excepciones quedan para
lo inesperado y van al registro de errores.

### Modelo de datos

```mermaid
erDiagram
    Categoria ||--o{ Producto : agrupa
    Producto ||--|{ Presentacion : tiene
    Presentacion ||--o{ MovimientoInventario : mueve
    Venta ||--|{ VentaLinea : incluye
    Compra ||--|{ CompraLinea : incluye
    Presentacion ||--o{ VentaLinea : "se vende en"
    Presentacion ||--o{ CompraLinea : "llega en"
    Venta |o--o{ MovimientoInventario : origina
    Compra |o--o{ MovimientoInventario : origina
    Cliente |o--o{ Venta : compra
    CanalVenta ||--o{ Venta : "por dónde"
    Venta ||--o{ Pago : recibe
    MetodoPago ||--o{ Pago : "con qué"
    Proveedor ||--o{ Compra : vende
    Proveedor |o--o{ Gasto : cobra
    CajaDiaria ||--o{ MovimientoDeCaja : registra
```

Aparte están `ConfiguracionNegocio`, `Acceso` y `BalanceGuardado`. La `Presentacion` es la que lleva las existencias y el costo.
Hoy cada producto tiene una sola y no se ve en pantalla. Está para que un producto pueda tener tallas y colores sin rehacer la
base.

### Decisiones de diseño

| Decisión | Por qué |
|---|---|
| El dinero se guarda en centavos enteros, con el tipo `Money` | SQLite no tiene decimales exactos. Así se suma y se ordena sin errores de redondeo |
| Las existencias cambian solo con movimientos | Siempre se puede saber por qué hay lo que hay, y nunca quedan negativas |
| Anular en vez de borrar | Una venta, una compra o un abono equivocados siguen contando su historia |
| La línea de venta copia el precio y el costo del momento | Cambiar un precio hoy no altera la ganancia de ayer |
| La caja usa el día en que se registró el pago | El cajón se cuenta hoy, aunque el documento tenga otra fecha |
| SQLite en modo WAL y respaldos revisados con `integrity_check` | Un corte de luz no debe dañar la base, y un respaldo dañado no sirve |
| La contraseña se guarda con PBKDF2 y 600.000 vueltas | No se puede leer en la base, y probar claves una por una sale lento |
| Gráficas dibujadas en WPF, sin biblioteca | Son pocas, siguen la paleta de la tienda y no cargan peso extra |

## Estructura del repositorio

```text
treoven/
├── src/
│   ├── Treoven.Domain/              Reglas del negocio
│   │   ├── Ventas/                  Venta, abonos, clientes y cartera
│   │   ├── Productos/               Producto, presentación, rentabilidad y rotación
│   │   ├── Inventario/              Movimientos de inventario
│   │   ├── Compras/  Gastos/  Caja/  Balance/
│   │   ├── Configuracion/  Seguridad/
│   │   └── Common/                  Money, Percentage, Resultado
│   │
│   ├── Treoven.Application/         Casos de uso, una carpeta por módulo
│   │   ├── Ventas/                  Ventas, cobros y recibos
│   │   ├── Respaldos/               Cuándo se hacen y cuáles se conservan
│   │   └── …
│   │
│   ├── Treoven.Infrastructure/
│   │   ├── Persistencia/
│   │   │   ├── Configuraciones/     Tablas, claves e índices
│   │   │   ├── Conversiones/        Money y Percentage a enteros
│   │   │   ├── Migraciones/
│   │   │   └── Repositorios/        Escritura y consultas
│   │   ├── Documentos/              Recibos y cierre de caja en PDF
│   │   ├── Imagenes/                Fotos y logo
│   │   ├── Respaldos/               Crear, revisar y restaurar
│   │   ├── Seguridad/               PBKDF2 y códigos de recuperación
│   │   └── Almacenamiento/          Dónde va cada archivo
│   │
│   └── Treoven.Desktop/
│       ├── Arranque/                Lo que se revisa al abrir
│       ├── Asistente/               La primera vez
│       ├── Shell/                   Ventana principal, menú y navegación
│       ├── Tema/                    Paletas, estilos, letras y logo
│       ├── Inicio/  Ventas/  Productos/  Inventario/  Compras/
│       ├── Gastos/  Caja/  Balance/  Ajustes/  Respaldos/  Seguridad/
│       └── Common/                  Controles y ayudas compartidas
│
├── tests/                           Un proyecto por capa, con las mismas carpetas
├── docs/                            Requisitos, guía de instalación e imágenes
├── instalador/                      Script de Inno Setup y el que arma todo
├── licencias/                       Condiciones de uso y avisos de terceros
│
├── Directory.Build.props            Versión, autor y reglas de compilación
├── Directory.Packages.props         Versión de cada biblioteca, en un solo lugar
├── .editorconfig                    Estilo del código
├── global.json                      Versión del SDK
└── Treoven.slnx                     La solución
```

El código está en español, igual que los requisitos. Si busca algo de la caja, está en la carpeta `Caja` de cada capa.

## Tecnologías

| | Versión | Para qué |
|---|---|---|
| [.NET](https://dotnet.microsoft.com/) y C# | 10 | Plataforma y lenguaje |
| WPF con [WPF-UI](https://github.com/lepoco/wpfui) | 4.3 | Interfaz |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | 8.4 | MVVM sin código repetido |
| [Entity Framework Core](https://learn.microsoft.com/ef/core/) con SQLite | 10 | Base de datos y migraciones |
| [PDFsharp y MigraDoc](https://github.com/empira/PDFsharp) | 6.2 | Recibos y cierre de caja |
| [Serilog](https://serilog.net/) | | Registro de errores |
| [xUnit](https://github.com/xunit/xunit) y [Shouldly](https://github.com/shouldly/shouldly) | 4.0 y 4.3 | Pruebas |
| [Inno Setup](https://jrsoftware.org/isinfo.php) | 6.6 o posterior | Instalador |

## Desarrollo

### Preparar el equipo

Hace falta Windows, Git y el [SDK de .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0). Sirve cualquier editor.

```powershell
git clone https://github.com/jonatanarrieta-ops/treoven.git
cd treoven
dotnet tool restore
dotnet build Treoven.slnx
```

### Ejecutar

```powershell
$env:TREOVEN_CARPETA_DATOS = "C:\temp\treoven-pruebas"
dotnet run --project src/Treoven.Desktop
```

`TREOVEN_CARPETA_DATOS` cambia la carpeta de los datos. Úsela siempre al desarrollar, para no tocar los de una tienda real. La
base se crea sola.

### Probar

```powershell
dotnet test --solution Treoven.slnx
dotnet test --project tests/Treoven.Domain.Tests
```

| Proyecto | Qué comprueba |
|---|---|
| `Treoven.Domain.Tests` | Cuentas, costos, abonos, anulaciones y caja, sin base de datos |
| `Treoven.Application.Tests` | Cada caso de uso, con repositorios falsos |
| `Treoven.Infrastructure.Tests` | SQLite de verdad, PDF, fotos, respaldos, y que los datos de la 1.0.0 se sigan abriendo |
| `Treoven.Desktop.Tests` | ViewModels, ventanas, teclado y contraste de las paletas |

Son más de 2.800 en total.

### Cambiar la base de datos

```powershell
dotnet ef migrations add NombreDelCambio --project src/Treoven.Infrastructure --startup-project src/Treoven.Infrastructure --output-dir Persistencia/Migraciones
```

La migración `Inicial` ya está en las tiendas y no se toca. Cada cambio es una migración nueva.

### Crear el instalador

```powershell
.\instalador\crear-instalador.ps1
```

Pide que no haya cambios sin confirmar en Git, para que cada instalador corresponda a un commit. Publica las versiones de 64 y
32 bits, las une en un solo archivo en `artefactos\instalador\` y muestra su SHA-256.

<details>
<summary>Publicar una versión</summary>

1. Cambie la versión en `Directory.Build.props`, en `licencias/CONDICIONES-DE-USO.txt` y en este archivo.
2. Confirme los cambios y corra el script.
3. Cree un Release en GitHub con la etiqueta `v<versión>` y adjunte `Treoven-Instalador.exe`. No le cambie el nombre: el botón
   de descarga apunta a él.

</details>

## Contribuir

Los errores y las ideas van en [Issues](https://github.com/jonatanarrieta-ops/treoven/issues). Diga qué estaba haciendo, qué
esperaba y qué decía el mensaje. **No adjunte respaldos ni la base de datos:** llevan los datos de los clientes de la tienda.

Si va a mandar código:

- Una regla del negocio va en `Domain`, con su prueba.
- La compilación debe quedar sin advertencias: se tratan como errores.
- `dotnet format Treoven.slnx --verify-no-changes` tiene que pasar.
- Los commits siguen la forma `tipo(módulo): qué cambia`, por ejemplo `fix(caja): …`.
- Un comentario explica por qué, no qué hace la línea.

## Documentación

| Documento | Contenido |
|---|---|
| [Guía de instalación](docs/guia-de-instalacion.md) | Instalar, restaurar, pasar a otro equipo y qué hacer si algo falla |
| [Requisitos funcionales](docs/requisitos-funcionales.md) | Todo lo que hace el programa, regla por regla |
| [Condiciones de uso](licencias/CONDICIONES-DE-USO.txt) | Lo que se acepta al instalar |
| [Avisos de terceros](licencias/AVISOS-DE-TERCEROS.txt) | Las licencias de todo lo que trae adentro |

## Licencia

Treoven es de **Jonatan David Arrieta Escobar** y se distribuye con la [licencia MIT](LICENSE).

Las letras son [IBM Plex](https://github.com/IBM/plex) y [Bricolage Grotesque](https://github.com/ateliertriay/bricolage), con
la SIL Open Font License 1.1. Las bibliotecas conservan sus propias licencias.
