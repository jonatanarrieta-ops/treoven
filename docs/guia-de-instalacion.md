# Guía de instalación de Ledger

Para quien instala Ledger en el computador de la tienda. No hace falta internet ni instalar nada más.

## Instalar

Necesita Windows 10 (versión 1607 o posterior) o Windows 11, y el archivo `Ledger-Instalador-1.0.0.exe`.

1. Entre a Windows con la cuenta que va a usar la tienda. Los datos quedan en esa cuenta.
2. Abra el instalador con doble clic.
3. El instalador no está firmado, así que Windows puede mostrar un aviso azul: "Windows protegió su PC". Si el archivo se
   lo entregó directamente quien le da Ledger, toque **Más información** y después **Ejecutar de todas formas**. Si lo
   recibió de otra parte, no lo abra.
4. Elija **Instalar para mí solamente** y siga con **Siguiente** e **Instalar**.
5. Al final, deje marcado **Abrir Ledger** y toque **Finalizar**.

Si Windows 11 lo bloquea y no ofrece **Ejecutar de todas formas**, puede ser el Control inteligente de aplicaciones. No
desactive ninguna protección: avísele a quien le entregó el programa.

Microsoft ya no da soporte a Windows 10 Home y Pro. Ledger funciona ahí, pero si el computador lo permite, conviene pasar a
Windows 11.

## La primera vez

Un asistente le pide cinco cosas: su negocio, la contraseña, el logo y los colores, el tipo de tienda y los datos del
recibo. Casi todo se puede cambiar después, en **Ajustes**.

Después de crear la contraseña aparece el **código de recuperación**, una sola vez. Anótelo en papel y guárdelo lejos del
computador. Marque **Ya anoté el código en un lugar seguro** para continuar.

**Si se pierden la contraseña y el código, no hay otra forma de entrar.** Si todavía sabe la contraseña y perdió el papel,
saque otro código en **Ajustes**, **Seguridad**, **Generar código nuevo**.

## Copiar un respaldo a una USB

Ledger guarda un respaldo cada día, al abrirlo, pero en el mismo computador. Si el computador se daña o se lo roban, esos
respaldos se van con él. Una vez por semana:

1. Conecte la memoria USB.
2. Vaya a **Ajustes**, **Respaldos** y toque **Guardar en USB o carpeta...**
3. Elija la memoria y espere el mensaje "Respaldo guardado en…".
4. Saque la memoria y guárdela fuera de la tienda.

## Cuidar los datos

Los datos y los respaldos **no están cifrados**. La contraseña de Ledger impide abrir el programa, pero no protege los
archivos: quien use su cuenta de Windows o tenga la USB puede leerlos.

- Póngale contraseña a la cuenta de Windows y bloquee la pantalla al alejarse (tecla Windows + L).
- Guarde la USB como si fuera plata.
- Si su Windows ofrece BitLocker o "Cifrado de dispositivo", actívelo y guarde aparte la clave que le entrega.

## Restaurar un respaldo

Sirve para volver a un día anterior o para pasar Ledger a otro computador. En un computador nuevo, instale Ledger y
complete primero el asistente.

1. Vaya a **Ajustes**, **Respaldos**.
2. Toque **Restaurar** al lado del respaldo que quiere o, si está en una USB, **Restaurar desde un archivo...**
3. Lea el aviso y toque **Continuar**. Escriba la contraseña con la que entró hoy y toque **Restaurar**.
4. Ledger se reinicia solo.

Todo lo de ahora se cambia por lo del respaldo. También vuelven **la contraseña y el código de recuperación de ese día**:
entre con esa contraseña. Antes de restaurar, Ledger guarda una copia de lo que había, que aparece en la lista como "Antes
de restaurar".

## Actualizar o desinstalar

Para actualizar, guarde un respaldo en la USB, cierre Ledger y abra el instalador nuevo. Se instala encima y sus datos
siguen ahí. Ledger no busca versiones nuevas por su cuenta.

Para desinstalar, use la configuración de Windows, en **Aplicaciones**. Los datos y los respaldos **no se borran**: si
vuelve a instalar Ledger en la misma cuenta de Windows, aparecen otra vez. Si va a vender o regalar el computador,
bórrelos aparte.

Si Ledger está abierto, el instalador y el desinstalador piden cerrarlo.

## Si algo falla

Todo lo de Ledger está en una carpeta. Para abrirla, presione la tecla Windows + R, escriba `%LOCALAPPDATA%\Ledger` y
presione Entrar.

| Archivo o carpeta | Qué tiene |
|---|---|
| `ledger.db`, `ledger.db-wal` y `ledger.db-shm` | Las ventas y los demás datos. Los dos últimos no siempre están. |
| `imagenes` | Las fotos de los productos y el logo |
| `respaldos` | Los respaldos hechos en este computador |
| `recibos` | Los recibos en PDF |
| `logs` | Los registros de errores, un archivo por día |

Si pide ayuda técnica, diga qué estaba haciendo y qué decía el mensaje, y envíe el archivo más reciente de `logs`.

### Si dice "No se pudo abrir la base de datos de Ledger"

No borre nada. Si puede, pida ayuda técnica antes de seguir. Si necesita volver a vender ya:

1. Copie toda la carpeta `Ledger` a una USB. Si algo sale mal, ahí queda todo.
2. En la carpeta `Ledger`, cree una carpeta llamada `apartado` y mueva a ella `ledger.db` y, si están, `ledger.db-wal` y
   `ledger.db-shm`. Mueva los tres juntos. Si Windows no muestra las extensiones, el primero aparece como `ledger`.
3. Abra Ledger. Empieza como nuevo: complete el asistente.
4. Vaya a **Ajustes**, **Respaldos**, **Restaurar desde un archivo...** y elija en la carpeta `respaldos` el más reciente de
   antes del daño. Si Ledger no lo acepta, pruebe con el anterior.
5. Al reiniciarse, entre con la contraseña del día de ese respaldo y revise las últimas ventas: lo registrado después de
   ese respaldo no estará.

Guarde la carpeta `apartado` y la copia de la USB: con ellas, la ayuda técnica puede intentar recuperar lo que falta.
