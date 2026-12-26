# Guía de instalación de Treoven

Para quien instala Treoven en el computador de la tienda. No hace falta internet ni instalar nada más.

Treoven es gratuito y de código abierto: nadie tiene que pagar ni pedir permiso para usarlo. Lo hizo Jonatan David Arrieta
Escobar. Contacto: jonatanarrietaescobar@gmail.com

## Antes de instalar en Windows 11

Windows 11 trae una protección llamada **Control inteligente de aplicaciones**, que Windows 10 no tiene. Cuando está activada,
solo deja abrir los programas que Microsoft reconoce como seguros o que tienen una firma digital válida. Treoven todavía no
está firmado, así que puede bloquearlo al instalar, o más adelante aunque ya funcionara.

**Mírelo antes de instalar.** Abra **Seguridad de Windows**, entre a **Control de aplicaciones y navegador** y busque
**Control inteligente de aplicaciones**:

- **Si está desactivado o no aparece,** puede instalar.
- **Si está activado,** no instale todavía: escriba al correo de contacto.
- **Si está en evaluación,** por ahora no bloquea nada, pero Windows puede activarlo solo después. Escriba al correo antes de
  empezar a usar Treoven en la tienda.

## Instalar

Necesita Windows 10 (versión 1607 o posterior) o Windows 11, y el archivo `Treoven-Instalador-1.0.0.exe`.

1. Entre a Windows con la cuenta que va a usar la tienda. Los datos quedan en esa cuenta.
2. Abra el instalador con doble clic.
3. El instalador no está firmado, así que Windows puede mostrar un aviso azul: "Windows protegió su PC". Si lo
   descargó de la página del proyecto o se lo entregó alguien de confianza, toque **Más información** y después **Ejecutar de
   todas formas**. Si lo recibió de otra parte, no lo abra.
4. Elija **Instalar para mí solamente**.
5. En **Acuerdo de Licencia**, lea la licencia y las condiciones de uso, marque **Acepto el acuerdo** y toque **Siguiente**.
   Si no las acepta, el instalador no sigue. Después quedan en la carpeta `licencias` del programa.
6. Siga con **Siguiente** e **Instalar**.
7. Al final, deje marcado **Abrir Treoven** y toque **Finalizar**.

Si Windows 11 lo bloquea y no ofrece **Ejecutar de todas formas**, vea
[Si Windows no deja abrir Treoven](#si-windows-no-deja-abrir-treoven).

Microsoft ya no da soporte a Windows 10 Home y Pro. Treoven está hecho para funcionar ahí, pero todavía no se ha probado en
un computador real con Windows 10. Si el suyo lo permite, conviene pasar a Windows 11.

## La primera vez

Un asistente le pide cinco cosas: su negocio, la contraseña, el logo y los colores, el tipo de tienda y los datos del
recibo. Casi todo se puede cambiar después, en **Ajustes**.

Después de crear la contraseña aparece el **código de recuperación**, una sola vez. Anótelo en papel y guárdelo lejos del
computador. Marque **Ya anoté el código en un lugar seguro** para continuar.

**Si se pierden la contraseña y el código, no hay otra forma de entrar.** Si todavía sabe la contraseña y perdió el papel,
saque otro código en **Ajustes**, **Seguridad**, **Generar código nuevo**. La única excepción es quedarse por fuera después
de restaurar un respaldo: vea [Si no puede entrar después de restaurar](#si-no-puede-entrar-después-de-restaurar).

**Treoven no hace factura electrónica ni tiquete POS electrónico.** Si su negocio está obligado a facturar, hágalo con un
sistema autorizado, además de registrar aquí la venta. Si no sabe si está obligado, pregúntele a su contador.

## Copiar un respaldo a una USB

Treoven guarda un respaldo cada día, aunque se quede abierto, pero en el mismo computador. Si el computador se daña o se lo
roban, esos respaldos se van con él. Una vez por semana:

1. Conecte la memoria USB.
2. Vaya a **Ajustes**, **Respaldos** y toque **Guardar en USB o carpeta...**
3. Elija la memoria y espere el mensaje "Respaldo guardado en…".
4. Saque la memoria y guárdela fuera de la tienda.

## Cuidar los datos

Los datos y los respaldos **no están cifrados**. La contraseña de Treoven impide abrir el programa, pero no protege los
archivos: quien use su cuenta de Windows o tenga la USB puede leerlos.

- Póngale contraseña a la cuenta de Windows y bloquee la pantalla al alejarse (tecla Windows + L).
- Guarde la USB como si fuera plata.
- Si su Windows ofrece BitLocker o "Cifrado de dispositivo", actívelo y guarde aparte la clave que le entrega.

## Los datos de sus clientes

El nombre, el contacto y las deudas de sus clientes son datos personales. **La tienda es la responsable de ellos** ante la ley
(Ley 1581 de 2012): Treoven solo los guarda en su computador y no los envía a nadie.

**Pida permiso antes de guardarlos.** Llene este aviso, póngalo en el mostrador y hágalo firmar o mándelo por mensaje al fiar.
Guarde la respuesta.

> [Nombre de la tienda], [NIT o cédula], [dirección], [teléfono y correo], guarda su nombre, su contacto, sus compras y lo que
> debe, para llevar su cuenta, entregarle recibos y recordarle los pagos. No vendemos ni compartimos esos datos. Usted puede
> pedir verlos, corregirlos, que los borremos cuando no haya una cuenta pendiente ni un deber legal de guardarlos, y quejarse
> ante la Superintendencia de Industria y Comercio. Escríbanos a [contacto]. Política completa: [dónde].
>
> Autorizo el uso de mis datos para esto. Nombre: ________ Fecha: ________ Firma: ________

La tienda también debe tener una política de tratamiento de datos, en papel o digital: qué datos guarda, para qué y cómo
reclamar. En el aviso, donde dice "Política completa", escriba dónde se puede leer. Si alguien pregunta por sus datos,
respóndale en máximo 10 días hábiles; si hace un reclamo, en máximo 15.

**Si alguien pide que lo borre y no debe nada:**

1. En **Clientes**, ábralo. Si no tiene ventas, toque **Eliminar** y listo.
2. Si tiene ventas, cambie el nombre por "Cliente retirado 1" (el siguiente será el 2), deje vacío el contacto y toque
   **Guardar**. Las ventas se conservan sin su nombre.
3. Borre todos los PDF de la carpeta `recibos` (vea [Si algo falla](#si-algo-falla)). No se pierde nada: puede volver a
   sacarlos desde cada venta, ya sin ese nombre.

Los respaldos de antes y los recibos que ya envió conservan sus datos. Si restaura uno de esos respaldos, repita los pasos.

**Al cobrar,** la Ley 2300 de 2023 pone estas reglas:

- Solo de lunes a viernes de 7 a. m. a 7 p. m. y los sábados de 8 a. m. a 3 p. m. Nunca domingos ni festivos.
- No más de una vez al día, ni por varios medios en la misma semana: si esta semana le escribió, no lo llame también.
- No vaya a cobrar a la casa ni al trabajo. La ley trae excepciones: pregúntele a un abogado antes de hacerlo.
- No les cobre a familiares ni a las referencias.

Tampoco publique listas de deudores.

**No le mande un respaldo a nadie,** tampoco para pedir ayuda, sin acordar antes por escrito para qué lo usará y cuándo lo
borrará: adentro van los datos de todos sus clientes.

Esta guía no reemplaza a un abogado.

## Restaurar un respaldo

Sirve para volver a un día anterior o para pasar Treoven a otro computador.

1. Vaya a **Ajustes**, **Respaldos**.
2. Toque **Restaurar** al lado del respaldo que quiere o, si está en una USB, **Restaurar desde un archivo...**
3. Lea el aviso y toque **Continuar**. Escriba la contraseña con la que entró hoy y toque **Restaurar**.
4. Treoven se reinicia solo.

Todo lo de ahora se cambia por lo del respaldo. También vuelven **la contraseña y el código de recuperación de ese día**:
entre con esa contraseña. Los recibos en PDF se borran, pero puede volver a sacarlos desde cada venta. Antes de restaurar,
Treoven guarda una copia de lo que había, que aparece en la lista como "Antes de restaurar".

**En un computador nuevo,** instale Treoven, complete el asistente y use **Restaurar desde un archivo...** con el respaldo de
la USB. No use los de la lista: Treoven acaba de guardar ahí uno de hoy, vacío. La contraseña que pide para restaurar es la
que creó en el asistente. Al terminar, revise **Ventas** y guarde un respaldo nuevo en la USB.

## Actualizar o desinstalar

Para actualizar, guarde un respaldo en la USB, cierre Treoven y abra el instalador nuevo. También pide aceptar la
licencia y las condiciones de uso. Se instala encima y sus datos siguen ahí. Treoven no busca versiones nuevas por su cuenta.

Para desinstalar, use la configuración de Windows, en **Aplicaciones**. Los datos y los respaldos **no se borran**: si
vuelve a instalar Treoven en la misma cuenta de Windows, aparecen otra vez.

Si va a vender o regalar el computador, los datos se borran aparte. Primero guarde un respaldo en la USB y compruebe que el
archivo quedó ahí. Después desinstale Treoven, presione la tecla Windows + R, escriba `%LOCALAPPDATA%`, presione Entrar,
borre la carpeta `Treoven` y vacíe la papelera. Hágalo en cada cuenta de Windows que haya usado Treoven.

Si Treoven está abierto, el instalador y el desinstalador piden cerrarlo. También cuenta si está abierto en otra cuenta de
Windows del mismo computador: entre a esa cuenta y ciérrelo ahí.

## Si algo falla

Todo lo de Treoven está en una carpeta. Para abrirla, presione la tecla Windows + R, escriba `%LOCALAPPDATA%\Treoven` y
presione Entrar.

| Archivo o carpeta | Qué tiene |
|---|---|
| `treoven.db`, `treoven.db-wal` y `treoven.db-shm` | Las ventas y los demás datos. Los dos últimos no siempre están. |
| `imagenes` | Las fotos de los productos y el logo |
| `respaldos` | Los respaldos hechos en este computador |
| `recibos` | Los recibos en PDF |
| `logs` | Los registros de errores y de cada respaldo restaurado, un archivo por día |

Si pide ayuda técnica, diga qué estaba haciendo y qué decía el mensaje, y envíe el archivo más reciente de `logs`.

### Si Windows no deja abrir Treoven

Puede ser el [Control inteligente de aplicaciones](#antes-de-instalar-en-windows-11) si aparece uno de estos mensajes:

- "Una directiva de Control de aplicaciones bloqueó este archivo."
- "Treoven no pudo abrirse por un error inesperado, así que se cerrará." Este también puede salir por otras causas.

El bloqueo no daña los datos: siguen en su computador. No desinstale Treoven, no borre su carpeta y no desactive ninguna
protección. Mire si ese control está activado y escriba al correo de contacto con el mensaje que le salió.

### Si avisa que queda poco espacio

Sale al abrir Treoven cuando al disco le queda menos de 1 GB. Vacíe la papelera y pase a una USB las fotos y los videos que no
use. No borre nada de la carpeta de Treoven.

### Si dice que no se pudo guardar

No cierre Treoven: lo que está en pantalla se perdería. Libere espacio en el disco, por ejemplo vaciando la papelera, y vuelva
a intentarlo. No borre nada de la carpeta de Treoven. Si el mensaje no asegura que faltó guardar, busque primero lo último que
hizo, para no registrarlo dos veces.

### Si pregunta por la fecha del computador

Treoven pregunta al abrir si la fecha del computador es anterior a lo último que se anotó o si pasaron más de dos meses. Si la
fecha está bien, toque **Sí, son correctas**. Si no, corríjala antes de vender: en la Configuración de Windows, **Hora e
idioma**, **Fecha y hora**. Si se daña cada vez que apaga el computador, suele ser la pila de adentro: pida que la cambien.

Si ya vendió con la fecha mal, corrija la fecha, cierre y vuelva a abrir Treoven, anule esas ventas y regístrelas otra vez.
Importa sobre todo con las que son a crédito: mientras no llegue la fecha con la que quedaron, no reciben abonos.

### Si no puede entrar después de restaurar

Pasa si no recuerda la contraseña del día de ese respaldo ni tiene el código de entonces. **Sus datos no se perdieron:**
están en la copia que Treoven guardó antes de restaurar. Se abre con la contraseña que usaba hasta ese momento.

1. **Cierre Treoven** y abra su carpeta, como se explica arriba.
2. **Busque la copia.** Abra la carpeta `respaldos`, ordénela por fecha de modificación y anote en papel la fecha y la hora
   del archivo más reciente que empiece por `respaldo-antes-de-restaurar`. **Si no hay ninguno, no siga: pida ayuda
   técnica.**
3. **Aparte los datos restaurados.** Vuelva a la carpeta de Treoven y cree una carpeta con la fecha de hoy, por ejemplo
   `apartado-2026-12-25`. Si ya existe, agréguele un número: `apartado-2026-12-25-2`. Mueva a ella `treoven.db` (puede
   aparecer como `treoven`) y, si están, `treoven.db-wal` y `treoven.db-shm`.
4. **Abra Treoven.** Empieza vacío, como nuevo. Complete el asistente y anote la contraseña que cree.
5. **Restaure la copia.** Vaya a **Ajustes**, **Respaldos** y busque en la lista el "Antes de restaurar" con la fecha y la
   hora que anotó. Toque **Restaurar** a su lado, **Continuar**, escriba la contraseña del asistente y toque **Restaurar**.
6. Treoven se reinicia. Entre con la contraseña que usaba antes de restaurar y revise **Ventas**.

### Si dice "No se pudo abrir la base de datos de Treoven"

No borre nada. Si puede, pida ayuda técnica antes de seguir. Si necesita volver a vender ya:

1. **Copie todo.** Abra la carpeta de Treoven, como se explica arriba, y cópiela completa a una USB.
2. **Anote los respaldos antes de volver a abrir Treoven.** Abra la carpeta `respaldos`, ordénela por fecha de modificación y
   anote en papel el nombre de los tres más recientes. Anote también el más reciente de la USB donde los guarda. Se llaman,
   por ejemplo, `respaldo-automatico-2026-12-25`. **Si no hay ninguno en ningún lado, no siga: pida ayuda técnica.**
3. **Aparte los datos dañados.** En la carpeta de Treoven, cree una carpeta con la fecha de hoy, por ejemplo
   `apartado-2026-12-25`. Si ya existe, agréguele un número: `apartado-2026-12-25-2`. Mueva a ella `treoven.db` (puede
   aparecer como `treoven`) y, si están, `treoven.db-wal` y `treoven.db-shm`.
4. **Abra Treoven.** Empieza vacío, como nuevo. Complete el asistente y anote la contraseña que cree.
5. **Restaure.** Vaya a **Ajustes**, **Respaldos**, **Restaurar desde un archivo...** y elija el más reciente de su papel, en
   la carpeta `respaldos` o en la USB. No elija uno de hoy que no esté en su papel: puede ser de la tienda vacía.
6. Toque **Continuar**, escriba la última contraseña con la que entró (la primera vez, la del asistente) y toque
   **Restaurar**. Treoven se reinicia. Entre con la contraseña del día de ese respaldo y revise **Ventas**: lo registrado
   después no estará.
7. **Si Treoven no acepta el archivo o la tienda aparece vacía,** repita los pasos 5 y 6 con el siguiente de su papel y
   después con otros más viejos. **Si ninguno sirve, no registre ventas en la tienda vacía: cierre Treoven y pida ayuda
   técnica.**
8. **Cuando todo esté bien, guarde un respaldo en la USB.** Ese día Treoven puede no hacer otro por su cuenta.

Guarde la carpeta `apartado` con la fecha y la copia de la USB: con ellas, la ayuda técnica puede intentar recuperar lo
que falta.
