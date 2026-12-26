# Ivranoq — Requisitos funcionales (versión 1.0)

Ivranoq es un programa de escritorio para Windows que lleva las ventas, el inventario, las compras, los gastos, la
cartera y la ganancia de una tienda local. Funciona sin internet y sin servidor, en el computador del negocio.

Este documento dice **qué hace el programa**. Cada requisito tiene un identificador (`RF-<módulo>-<número>`) que
también se cita en los comentarios del código cuando explican una regla de fondo.

**Estado de cada requisito**
- **Hecho:** está en la versión 1.0.
- **Hecho, sin probar en todos:** está en la versión 1.0, pero falta probarlo en algunos equipos. El requisito dice cuáles.

Lo que queda para la segunda versión está en la sección final.

## 1. General

| Id | Requisito | Estado |
|---|---|---|
| RF-GEN-01 | El dinero se maneja en pesos y se calcula exacto, hasta el centavo. | Hecho |
| RF-GEN-02 | Cada registro tiene un identificador interno único, asignado al crearlo. | Hecho |
| RF-GEN-03 | Las ventas y las compras tienen un número consecutivo que es el que ve la persona usuaria; el identificador interno nunca se muestra. | Hecho |
| RF-GEN-04 | Los datos viven en `%LOCALAPPDATA%\Ivranoq`, fuera de la carpeta del programa. La variable `IVRANOQ_CARPETA_DATOS` permite usar otra carpeta (por ejemplo, para pruebas). | Hecho |
| RF-GEN-05 | Solo se puede abrir una copia del programa por carpeta de datos. | Hecho |
| RF-GEN-06 | La búsqueda de texto ignora tildes y mayúsculas. | Hecho |
| RF-GEN-07 | Los errores esperados (validaciones) se muestran como avisos claros; los inesperados se anotan en un registro diario de errores, que al abrir también anota la versión del programa, la de Windows y el espacio libre. Si el disco no deja guardar, el aviso lo dice y no se pierde lo que está en pantalla. | Hecho |
| RF-GEN-08 | Al abrir, si la fecha y la hora del computador son anteriores (por más de 10 minutos) a la última venta, abono, compra o cambio de existencias, o pasaron más de 60 días, se pregunta si son correctas. No impide trabajar. | Hecho |
| RF-GEN-09 | Al abrir, si al disco de los datos le queda menos de 1 GB, se avisa y se dice qué hacer. | Hecho |

## 2. Acceso y seguridad

| Id | Requisito | Estado |
|---|---|---|
| RF-SEG-01 | La primera vez se crea la contraseña de acceso (mínimo 8 caracteres, máximo 128) y se entrega un código de recuperación de 20 símbolos, legible, que se muestra una sola vez. | Hecho |
| RF-SEG-02 | Cada vez que se abre el programa se pide la contraseña. La contraseña y el código nunca se guardan como se escribieron, así que no se pueden leer en los archivos. | Hecho |
| RF-SEG-03 | Con el código de recuperación se puede definir una contraseña nueva. | Hecho |
| RF-SEG-04 | Desde Ajustes se cambia la contraseña y se genera un código de recuperación nuevo. | Hecho |
| RF-SEG-05 | Al cerrar la ventana con la X se pide confirmación, con el sonido de aviso de Windows, y se avisa lo que se perdería: una venta sin cobrar, un cliente o un gasto sin guardar, o el código de recuperación sin anotar. Menos la venta, que sigue ahí al volver, también se pregunta al cambiar de página. | Hecho |
| RF-SEG-06 | El acceso y la recuperación toman el estilo y la identidad del negocio. | Hecho |

## 3. Productos e inventario

| Id | Requisito | Estado |
|---|---|---|
| RF-PRO-01 | Crear, editar y desactivar productos con código (único sin importar mayúsculas), nombre, categoría, precio real (costo), precio de venta y stock mínimo. Se avisa si el precio de venta queda por debajo del costo. | Hecho |
| RF-PRO-02 | Un producto con stock inicial deja un movimiento de entrada en el kardex. El stock solo cambia mediante movimientos de inventario; nunca se edita directo y nunca queda negativo. | Hecho |
| RF-PRO-03 | Cada producto puede tener una foto. Se guarda en dos tamaños (detalle y miniatura, JPEG), con la orientación corregida y la transparencia sobre fondo blanco; la original no se conserva. | Hecho |
| RF-PRO-04 | Cambiar a mano el precio real de un producto con unidades en la tienda queda en el kardex como un movimiento sin unidades. | Hecho |
| RF-PRO-05 | Cada producto tiene una o más presentaciones; en la 1.0 tiene exactamente una, creada con él y oculta en pantalla. Stock, precio real, kardex y líneas de venta y de compra apuntan a la presentación. | Hecho |
| RF-PRO-06 | Ajuste manual de stock (daño, pérdida, conteo físico) con motivo; positivo entra, negativo sale. | Hecho |
| RF-PRO-07 | Kardex: historial de movimientos de un producto en su propia página, del más reciente al más antiguo y agrupado por día, con lo que quedaba después de cada uno, gráfico de existencias, filtro por fechas y ajuste de stock. | Hecho |
| RF-PRO-08 | Categorías creables desde el propio formulario del producto; una categoría repetida (sin importar tildes ni mayúsculas) se reutiliza y se reactiva si estaba desactivada. | Hecho |
| RF-PRO-09 | Productos "por reponer" cuando el stock llega al mínimo; el aviso aparece en Inicio y en la lista, donde también filtra. | Hecho |
| RF-PRO-10 | Lista de productos agrupada por categoría con valor del inventario, avisos que filtran (por reponer, sin vender en 60 días, ganancia menor al 25 % del precio de venta), foto pequeña, barra de stock y detalle al lado. También se puede ordenar por los más vendidos de los últimos 60 días. | Hecho |

## 4. Compras

| Id | Requisito | Estado |
|---|---|---|
| RF-COM-01 | Registrar una compra de mercancía con proveedor, fecha, líneas (producto, cantidad, costo por unidad) y cargos adicionales (envío, impuestos). Sube el stock y deja movimientos en el kardex; se guarda todo o nada. La fecha no puede ser posterior al mes actual. | Hecho |
| RF-COM-02 | El precio real del producto pasa a ser el costo promedio ponderado: (stock × costo actual + entra × costo que entra) ÷ stock nuevo. Los cargos adicionales se reparten en proporción al valor de cada línea y la última línea recibe el sobrante del redondeo. | Hecho |
| RF-COM-03 | Anular una compra saca del stock lo que entró y devuelve el precio real al de antes; si después hubo otra compra o cambió el precio real, se descuenta del promedio lo que se anula. Si alguna parte ya se vendió o se ajustó, no se anula nada. | Hecho |
| RF-COM-04 | Los proveedores se guardan una vez (sin importar tildes ni mayúsculas) y se comparten entre compras y gastos; si se escribe un contacto nuevo, se actualiza. | Hecho |
| RF-COM-05 | Lista de compras con filtro por fecha, búsqueda por proveedor o producto y detalle de cada una. Las anuladas se muestran solo si se piden y no suman en los totales. | Hecho |
| RF-COM-06 | Compras agrupadas por mes, con las fotos de lo que llegó y el detalle al lado. | Hecho |

## 5. Ventas

| Id | Requisito | Estado |
|---|---|---|
| RF-VEN-01 | Realizar una venta con líneas (producto, cantidad y precio por línea, que por defecto es el precio de venta), de contado o a crédito. No se puede vender más que el stock. | Hecho |
| RF-VEN-02 | Al cobrar, la venta, el cliente, el stock y los movimientos del kardex se guardan juntos: todo o nada. El costo de cada línea y su precio quedan tal como eran al vender. | Hecho |
| RF-VEN-03 | Cada venta registra el método de pago, el canal de venta (presencial o virtual) y una comisión opcional del canal. La comisión no cambia lo que paga ni lo que debe el cliente: solo resta de la ganancia. | Hecho |
| RF-VEN-04 | Atajos: F2 busca el producto y F12 cobra. | Hecho |
| RF-VEN-05 | Al elegir un cliente guardado se propone su contacto; un cliente nuevo se crea al vender. | Hecho |
| RF-VEN-06 | Vender con la vitrina: fichas con foto grande, filtros por categoría, aviso de lo que queda por agotarse y venta en curso a la derecha. | Hecho |

## 6. Consulta y gestión de ventas

| Id | Requisito | Estado |
|---|---|---|
| RF-CON-01 | Ver las ventas con filtro por periodo, estado (pagada, debe, anulada) y texto (número de venta o nombre del cliente). Los totales nunca cuentan las anuladas. | Hecho |
| RF-CON-02 | El día final del filtro se incluye completo. | Hecho |
| RF-CON-03 | Detalle de una venta: líneas, pagos, saldo, comisión y estado. | Hecho |
| RF-CON-04 | Después de vender solo se corrigen datos que no cambian montos ni inventario: cliente y su contacto, canal, la fecha acordada en las ventas a crédito y el método de pago en las de contado. | Hecho |
| RF-CON-05 | Anular una venta devuelve el stock con el costo con que salió, promediado con el del stock actual. | Hecho |
| RF-CON-06 | Una venta anulada guarda el motivo; sus pagos dejan de contar. | Hecho |
| RF-CON-07 | La comisión de una venta se puede cambiar o quitar sin alterar lo que debe el cliente. | Hecho |
| RF-CON-08 | Lista de ventas agrupada por día con total diario, fotos de lo vendido y detalle al lado (línea de tiempo de abonos, barra de avance). | Hecho |

## 7. Crédito y clientes

| Id | Requisito | Estado |
|---|---|---|
| RF-CRE-01 | Una venta a crédito admite un abono inicial al venderla y abonos posteriores; el saldo siempre es el total menos los pagos vigentes. | Hecho |
| RF-CRE-02 | Un abono debe ser mayor que cero, no puede superar el saldo ni tener fecha anterior a la venta o futura; al llegar a cero la venta queda pagada. | Hecho |
| RF-CRE-03 | "Saldar" registra de una vez lo que falta. | Hecho |
| RF-CRE-04 | Un abono de hoy guarda la hora real; uno de otra fecha, el inicio de ese día. | Hecho |
| RF-CRE-05 | Cartera por cliente: cuánto debe cada uno, cuántas ventas debe y cuánto debe el negocio por cobrar en total. | Hecho |
| RF-CRE-06 | Clientes guardados con nombre y contacto; dos clientes no pueden llamarse igual (sin importar tildes ni mayúsculas). | Hecho |
| RF-CRE-07 | El pago de una venta de contado no se anula por separado: si hubo un error, se anula la venta. | Hecho |
| RF-CRE-08 | Un abono registrado por error no se borra: se anula con motivo. | Hecho |
| RF-CRE-09 | Solo se elimina un cliente sin ventas; el historial nunca se pierde. | Hecho |
| RF-CRE-10 | Clientes en tarjetas, con resumen de lo que deben, fecha acordada de pago opcional en las ventas a crédito y aviso de quienes llevan más de 30 días sin abonar. | Hecho |

## 8. Gastos

| Id | Requisito | Estado |
|---|---|---|
| RF-GAS-01 | Registrar gastos fijos (arriendo, luz…) y variables (bolsas, empaques…) con concepto, fecha, valor mayor que cero, proveedor opcional y nota. | Hecho |
| RF-GAS-02 | Editar y borrar un gasto: no mueve inventario ni saldos. | Hecho |
| RF-GAS-03 | Filtrar por periodo y texto (concepto o proveedor); sugerir conceptos y proveedores ya usados al escribir. | Hecho |
| RF-GAS-04 | Mostrar los gastos fijos del mes anterior que todavía no están en el actual y proponerlos uno por uno en el formulario, con el mismo valor y el mismo día (o el último del mes si es más corto), para revisarlos antes de guardar. Nada se registra solo. | Hecho |
| RF-GAS-05 | Las compras de mercancía no son gastos: van al módulo de Compras porque además suben el stock. | Hecho |
| RF-GAS-06 | Gastos agrupados por tipo con el total de cada grupo y del periodo. La casilla "Pagado con plata de la caja" resta el gasto de lo que debe haber en el cajón el día en que se registra; la lista dice cuáles se pagaron así. | Hecho |

## 9. Balance

| Id | Requisito | Estado |
|---|---|---|
| RF-BAL-01 | Balance de un periodo elegido: ventas brutas, comisiones, ventas netas, costo de lo vendido, utilidad bruta, gastos fijos y variables, utilidad neta, dinero recibido, por cobrar, compras e inventario. Las ventas, compras y abonos anulados no cuentan. La página aclara que es un resumen para el dueño y no un estado financiero. | Hecho |
| RF-BAL-02 | Utilidad neta = ventas brutas − comisiones − costo de lo vendido − gastos. Las compras no se restan: son inventario. | Hecho |
| RF-BAL-03 | Gráficas: ventas por día, ventas por canal (una barra por cada uno), dinero recibido por método de pago y ventas por categoría. | Hecho |
| RF-BAL-04 | Balances guardados: una copia de los indicadores de un periodo para consultarla después. No cierra nada; los datos se pueden seguir corrigiendo. | Hecho |
| RF-BAL-05 | La cartera y el inventario se calculan **al cierre del periodo** (lo que se debía y lo que valía el inventario en esa fecha), no con el estado de hoy. El precio de venta del inventario solo se muestra para el periodo actual. | Hecho |
| RF-BAL-06 | Comparación con el periodo anterior: un mes completo con el mes anterior completo, un año con el anterior y cualquier otro rango con los mismos días justo antes. | Hecho |
| RF-BAL-07 | Inicio: saludo con la fecha, botones "Registrar gasto" y "Nueva venta", y tira de cifras: vendido hoy, ganancia del mes con la del mes anterior completo como referencia, por cobrar con aviso de los clientes que llevan más de 30 días sin abonar, y el dinero en caja. | Hecho |
| RF-BAL-08 | Inicio con gráfica de ventas de los últimos 14 días, lista "Por reponer" con foto que lleva a Productos y, en la tira de cifras, "En caja ahora", que lleva a Caja: con la caja abierta, lo que debe haber; cerrada, lo que se contó más el efectivo que entró y menos el que salió después de cerrar, y lo avisa (corregir un pago o un gasto anterior no la cambia); si no, "Sin abrir" o "Sin cerrar" con el día que quedó pendiente. | Hecho |

## 10. Ajustes

| Id | Requisito | Estado |
|---|---|---|
| RF-CFG-01 | Datos del negocio (nombre y contacto) y logo propio opcional; sin logo se muestran las iniciales del negocio. | Hecho |
| RF-CFG-02 | Listas editables: métodos de pago, canales de venta (con una marca de virtual que no cambia ninguna cifra) y categorías. Se pueden crear, renombrar, ordenar y desactivar; un elemento en uso no se borra, solo se desactiva. | Hecho |
| RF-CFG-03 | Hay una sola configuración por base de datos. | Hecho |
| RF-CFG-04 | El negocio elige entre seis paletas de color probadas (con contraste suficiente para leer bien); el cambio se ve al instante, sin reiniciar. Ninguna paleta es la de otra marca. | Hecho |
| RF-CFG-05 | Datos del recibo: NIT o cédula, dirección, teléfono, mensaje al pie y formato por defecto. | Hecho |
| RF-CFG-06 | Los métodos de pago llevan la marca "Va al cajón" (es efectivo). Cambiarla vale para los pagos que se registren desde ese momento; los anteriores no cambian. | Hecho |

## 11. Respaldos

| Id | Requisito | Estado |
|---|---|---|
| RF-RES-01 | Un respaldo automático por día, al abrir el programa o al cambiar el día si se quedó abierto, conservado por niveles (diario, semanal, mensual) para poder volver a cualquier mes del último año. Los manuales nunca se borran solos. Si el respaldo nuevo no pasa la revisión, se avisa y se descarta, y no se borra ninguno anterior. Si el reloj del computador se atrasó, se hace otro aunque ya haya uno con esa fecha. | Hecho |
| RF-RES-02 | Un respaldo es un `.zip` con la base de datos y las fotos de los productos. | Hecho |
| RF-RES-03 | Hacer un respaldo manual en una carpeta elegida. | Hecho |
| RF-RES-04 | Restaurar desde un respaldo, pidiendo la contraseña: se revisa que sea de Ivranoq y que este programa sepa abrirlo, y se reemplazan la base y las fotos. Antes se guarda una copia para poder deshacerlo. El programa se bloquea mientras tanto y al terminar se reinicia. Vuelven también la contraseña y el código de recuperación de ese día, y se borran los PDF de `recibos`, que se vuelven a crear desde cada venta. El registro diario anota la fecha del respaldo restaurado. | Hecho |
| RF-RES-05 | Las copias de antes de restaurar o de actualizar se guardan aparte y se conservan solo un tiempo corto: sirven para deshacer algo reciente. | Hecho |

## 12. Instalación

| Id | Requisito | Estado |
|---|---|---|
| RF-INS-01 | Instalador de Windows (Inno Setup) que conserva los datos al reinstalar o actualizar. | Hecho |
| RF-INS-02 | Hecho para Windows 10 (1607 o posterior) y Windows 11, de 64 o 32 bits, también ARM. El instalador de la 1.0.0 se probó en Windows Sandbox, con Windows 11 de 64 bits y sin internet: instalar para un usuario y para todos, actualizar desde una versión de prueba 0.9.0 con el programa abierto, desinstalar con el programa abierto, volver a instalar sin perder los datos y restaurar un respaldo en un Windows limpio. El instalador y el programa no están firmados: con el Control inteligente de aplicaciones de Windows 11 activo, en esa prueba Windows bloqueó los dos. La versión de 32 bits del programa se probó en Windows 11 de 64 bits, sin el instalador. Sin probar todavía: un computador con Windows 10, un Windows de 32 bits y un equipo ARM. | Hecho, sin probar en todos |
| RF-INS-03 | El programa es gratuito y de código abierto, con licencia MIT. El instalador muestra la licencia y las condiciones de uso y no sigue si no se aceptan, también al actualizar. Quedan en la carpeta `licencias` del programa. Las propiedades de `Ivranoq.exe` dicen el autor; Ajustes, junto al logo del programa, dice además la licencia y el correo de contacto. | Hecho |

## 13. Funciones nuevas de la 1.0

Estas funciones completan la primera versión pública, además de los requisitos de las secciones anteriores.

### 13.1 Interfaz y estilo (RF-UI)

| Id | Requisito | Estado |
|---|---|---|
| RF-UI-01 | Estilo "libro de caja con menú de íconos": riel vertical oscuro a la izquierda con ícono y texto corto, el elemento activo pintado con el color del negocio, y arriba el logo del negocio o sus iniciales. Orden: Inicio, Vender, Ventas, Clientes, Productos, Compras, Gastos, Caja, Balance y, abajo, Ajustes. | Hecho |
| RF-UI-02 | Contenido sobre un gris muy claro con paneles blancos de borde fino; los números primero y alineados. | Hecho |
| RF-UI-03 | Ninguna tabla plana: cada lista toma la forma que mejor muestra lo que contiene. | Hecho |
| RF-UI-04 | El detalle de un elemento se abre en un panel a la derecha; las ventanas aparte quedan para formularios y confirmaciones. | Hecho |
| RF-UI-05 | Tipografías abiertas (OFL) embebidas en el programa: IBM Plex Sans para la interfaz, IBM Plex Mono para las cifras destacadas y los códigos, y Bricolage Grotesque para el título y el total de Vender, con su licencia junto al programa. | Hecho |
| RF-UI-06 | Accesible: foco visible con teclado y contraste suficiente en todas las paletas. | Hecho |
| RF-UI-07 | La barra de título lleva el nombre del negocio. | Hecho |

### 13.2 Identidad del negocio (RF-IDE)

| Id | Requisito | Estado |
|---|---|---|
| RF-IDE-01 | El nombre del negocio aparece en la barra de título, el menú, los recibos y el saludo. | Hecho |
| RF-IDE-02 | Logo opcional (PNG, hasta 800 px); sin logo se muestran las iniciales del negocio sobre el color de la paleta. | Hecho |

### 13.3 Recibo de venta en PDF (RF-REC)

| Id | Requisito | Estado |
|---|---|---|
| RF-REC-01 | Toda venta y todo abono tienen su recibo en PDF, que se crea al pedirlo: al cobrar, al registrar un abono o desde el detalle de la venta. Se puede volver a sacar cuando se quiera; cobrar no crea ningún archivo. | Hecho |
| RF-REC-02 | El recibo **no es una factura**: se titula "Recibo de venta" o "Recibo de abono" y lleva al pie "Recibo interno. No es factura electrónica de venta ni documento equivalente (tiquete POS)." | Hecho |
| RF-REC-03 | Contenido: logo y nombre del negocio; NIT o cédula, dirección y teléfono si se configuraron; número; fecha y hora (sin hora en un abono de otro día); cliente, si no es de mostrador; líneas (producto, cantidad, precio, subtotal); total; forma de pago; si es a crédito, lo abonado, lo que falta y la fecha acordada; mensaje del pie. El de un abono dice de qué venta es y cuánto se había pagado. Nunca muestra comisión, canal ni costo. | Hecho |
| RF-REC-04 | El recibo de una venta lleva el número de la venta; el de un abono, ese número y su orden de registro (9-1, 9-2). Los abonos anulados cuentan, así que un número nunca cambia ni se repite. No hay numeración aparte. | Hecho |
| RF-REC-05 | El recibo muestra la situación de ese momento: el saldo se calcula con los pagos registrados hasta el recibo. Lo que se corrige después (el nombre del cliente, el método de pago, los datos del negocio) sale corregido. | Hecho |
| RF-REC-06 | El abono inicial de una venta a crédito va dentro del recibo de la venta, sin recibo aparte. | Hecho |
| RF-REC-07 | El recibo de una venta o abono anulado se puede volver a sacar y sale marcado "ANULADO" con la fecha y el motivo. | Hecho |
| RF-REC-08 | Dos formatos: tirilla (angosto, para enviar por mensaje; por defecto) y media carta (para imprimir). El formato por defecto se elige en Ajustes y se puede cambiar en cada recibo. Si la media carta sigue en otra hoja, cada una dice de qué recibo es. | Hecho |
| RF-REC-09 | El PDF se guarda en la carpeta `recibos` de los datos del programa y se ofrece copiarlo para pegarlo en un chat, abrirlo o mostrarlo en su carpeta. No entra al respaldo: se vuelve a sacar desde la venta. | Hecho |

### 13.4 Caja diaria (RF-CAJ)

| Id | Requisito | Estado |
|---|---|---|
| RF-CAJ-01 | Abrir caja con la plata para empezar (puede ser cero), desde la pantalla Caja o al cobrar la primera venta del día. Propone la de la última caja. Al cobrar se puede vender sin abrirla: el programa lo ofrece, no bloquea. Lo que ya entró o salió ese día queda incluido al abrir. | Hecho |
| RF-CAJ-02 | Una caja por día calendario. Lo que debe haber en el cajón es la plata para empezar más las ventas y los abonos en efectivo, menos los gastos marcados "Pagado con plata de la caja", más lo que se mete y menos lo que se saca, siempre con motivo. No se puede sacar más de lo que debe haber. La pantalla muestra esa cuenta por rubros y cada movimiento con su hora; los pagos que no son efectivo van aparte, por método. | Hecho |
| RF-CAJ-03 | El efectivo cuenta el día en que se registra en el programa, no la fecha del documento; por eso cada pago, gasto y movimiento guarda su momento de registro. Anular un pago en efectivo de otro día resta el día en que se anula, como "Devoluciones de otros días". | Hecho |
| RF-CAJ-04 | Cerrar caja: se cuenta el efectivo (por billetes y monedas, o solo el total) y el programa dice si cuadra, sobra o falta; si no cuadra, pide una nota. La caja de hoy se puede volver a abrir hasta que termina el día, y para cerrarla se cuenta otra vez; la de un día pasado queda fija. Lo guardado al cerrar no se reescribe: si después cambia algo de ese día (una venta posterior, el método de un pago, un gasto), se muestra al lado cuánto debía haber, y la caja de los demás días no cambia. | Hecho |
| RF-CAJ-05 | Días anteriores: las cajas cerradas por mes, con la cuenta de cada una y si cuadró, y filtro por periodo. Un día con pagos en efectivo y sin caja abierta aparece como "Sin caja", sin cuadre, desde el día de la primera caja. El cierre se guarda en un PDF de media carta en la carpeta que se elija, desde la caja cerrada o desde Días anteriores, y se abre al terminar. | Hecho |
| RF-CAJ-06 | Una caja sin cerrar se avisa desde el día siguiente y debe cerrarse antes de abrir la nueva; mientras tanto se puede seguir vendiendo. Su cuenta solo tiene lo de su día, y al cerrarla se avisa cuánto efectivo entró después, para no contarlo. | Hecho |
| RF-CAJ-07 | Las compras no tocan la caja; si se paga una compra con efectivo del cajón, se registra sacando la plata con su motivo. | Hecho |

### 13.5 Asistente de primer uso (RF-ASI)

| Id | Requisito | Estado |
|---|---|---|
| RF-ASI-01 | Muestra el logo del programa hasta que la tienda tiene nombre. Paso a paso: nombre del negocio; contraseña y código de recuperación; logo y paleta con vista previa; tipo de tienda; datos del recibo (opcionales), con el aviso de que el programa no hace factura electrónica. | Hecho |
| RF-ASI-02 | Tipo de tienda: Ropa, Calzado, Ropa y calzado o General. Según el tipo se crean categorías iniciales, editables después. | Hecho |
| RF-ASI-03 | Los métodos de pago iniciales (Efectivo, Nequi, Daviplata, Transferencia y Tarjeta) y los canales iniciales (Tienda presencial; WhatsApp y Redes sociales, virtuales) ya se crean con la base de datos; el asistente no los cambia. | Hecho |

### 13.6 Preparado por dentro, sin pantalla

Presentaciones de producto (RF-PRO-05) con atributos de talla y color vacíos; la base queda lista para las pantallas
de tallas y colores y para sincronizar con la nube de la segunda versión.

## 14. Fuera de alcance de la 1.0 (segunda versión)

- Código de barras: lector, códigos internos, etiquetas y conteo por escaneo.
- Impresora térmica.
- Pantallas de tallas y colores.
- Sincronización con la nube (respaldo y abrir en otro equipo).
- Cambios y devoluciones parciales.
- Descuentos y promociones.
- Cuentas por pagar a proveedores.
- Exportar a Excel o PDF (más allá del recibo y de la caja).
- Factura electrónica.
- Varios usuarios o roles; varias cajas vendiendo a la vez.
