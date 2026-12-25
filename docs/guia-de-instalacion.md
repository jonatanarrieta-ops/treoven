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

Microsoft ya no da soporte a Windows 10 Home y Pro. Ledger está hecho para funcionar ahí, pero todavía no se ha probado en
un computador real con Windows 10. Si el suyo lo permite, conviene pasar a Windows 11.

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

Sirve para volver a un día anterior o para pasar Ledger a otro computador.

1. Vaya a **Ajustes**, **Respaldos**.
2. Toque **Restaurar** al lado del respaldo que quiere o, si está en una USB, **Restaurar desde un archivo...**
3. Lea el aviso y toque **Continuar**. Escriba la contraseña con la que entró hoy y toque **Restaurar**.
4. Ledger se reinicia solo.

Todo lo de ahora se cambia por lo del respaldo. También vuelven **la contraseña y el código de recuperación de ese día**:
entre con esa contraseña. Antes de restaurar, Ledger guarda una copia de lo que había, que aparece en la lista como "Antes
de restaurar".

**En un computador nuevo,** instale Ledger, complete el asistente y use **Restaurar desde un archivo...** con el respaldo de
la USB. No use los de la lista: Ledger acaba de guardar ahí uno de hoy, vacío. La contraseña que pide para restaurar es la
que creó en el asistente. Al terminar, revise **Ventas** y guarde un respaldo nuevo en la USB.

## Actualizar o desinstalar

Para actualizar, guarde un respaldo en la USB, cierre Ledger y abra el instalador nuevo. Se instala encima y sus datos
siguen ahí. Ledger no busca versiones nuevas por su cuenta.

Para desinstalar, use la configuración de Windows, en **Aplicaciones**. Los datos y los respaldos **no se borran**: si
vuelve a instalar Ledger en la misma cuenta de Windows, aparecen otra vez.

Si va a vender o regalar el computador, los datos se borran aparte. Primero guarde un respaldo en la USB y compruebe que el
archivo quedó ahí. Después desinstale Ledger, presione la tecla Windows + R, escriba `%LOCALAPPDATA%`, presione Entrar,
borre la carpeta `Ledger` y vacíe la papelera. Hágalo en cada cuenta de Windows que haya usado Ledger.

Si Ledger está abierto, el instalador y el desinstalador piden cerrarlo. También cuenta si está abierto en otra cuenta de
Windows del mismo computador: entre a esa cuenta y ciérrelo ahí.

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

1. **Copie todo.** Abra la carpeta de Ledger, como se explica arriba, y cópiela completa a una USB.
2. **Anote el respaldo bueno antes de volver a abrir Ledger.** Entre a la carpeta `respaldos` y ordénela por fecha de
   modificación. Anote en papel el nombre completo de los tres más recientes. Se llaman, por ejemplo,
   `respaldo-automatico-2026-12-25` o `Ledger-respaldo-2026-12-25_0339`. Si no hay ninguno, use el que guardó en su USB.
3. **Aparte los datos dañados.** Vuelva a la carpeta de Ledger, cree ahí una carpeta llamada `apartado` y mueva a ella
   `ledger.db` y, si están, `ledger.db-wal` y `ledger.db-shm`. Si Windows no muestra las extensiones, el primero aparece
   como `ledger`.
4. **Abra Ledger.** Empieza vacío, como nuevo. Complete el asistente y anote la contraseña que cree.
5. **Restaure el que anotó.** Vaya a **Ajustes**, **Respaldos**, **Restaurar desde un archivo...** Entre a la carpeta
   `respaldos` y elija el más reciente de los que anotó. No elija uno que no esté en su papel: al abrirse vacío, Ledger
   pudo guardar ahí un respaldo de hoy, también vacío.
6. Toque **Continuar**, escriba la contraseña que acaba de crear en el asistente y toque **Restaurar**. Si Ledger dice que
   el archivo está dañado, pruebe con el siguiente de su papel.
7. Ledger se reinicia. Entre con la contraseña que usaba el día de ese respaldo y revise **Ventas**. Lo registrado después
   de ese respaldo no estará.
8. **Si la tienda aparece vacía,** ese no era el respaldo bueno. Repita los pasos 5 a 7 con el siguiente de su papel.
   Cuando le pida la contraseña para restaurar, escriba la última con la que entró.
9. **Cuando todo esté bien, guarde un respaldo en la USB,** como se explica en "Copiar un respaldo a una USB". Ese día
   Ledger puede no hacer otro por su cuenta.

Guarde la carpeta `apartado` y la copia de la USB: con ellas, la ayuda técnica puede intentar recuperar lo que falta.
