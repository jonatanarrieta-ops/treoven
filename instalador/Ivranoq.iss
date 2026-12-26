; Instalador de Ledger (Inno Setup 6). Se compila con instalador\crear-instalador.ps1, que publica antes las dos
; versiones del programa y le pasa la versión, el titular, los derechos y el espacio que ocupa.
;
; Un solo instalador para cualquier Windows 10 u 11:
;   - Windows de 64 bits (Intel/AMD, y también Windows 11 en ARM, que ejecuta programas x64): versión x64.
;   - Windows de 32 bits (y Windows 10 en ARM, que solo ejecuta programas x86): versión x86.
; Las dos versiones son autocontenidas: traen .NET adentro y no hay que instalar nada más.

[Setup]
AppId={{07E09C90-5ADF-425E-A1E9-7F1E71F1B455}
AppName=Ledger
AppVersion={#Version}
AppVerName=Ledger {#Version}
AppPublisher={#Titular}
AppCopyright={#Derechos}
LicenseFile=..\licencias\CONDICIONES-DE-USO.txt
DefaultDirName={autopf}\Ledger
DefaultGroupName=Ledger
DisableProgramGroupPage=yes
; Los datos no van en la carpeta del programa sino en la del usuario (AppData\Local\Ledger): actualizar o
; desinstalar no los toca.
OutputDir=..\artefactos\instalador
OutputBaseFilename=Ledger-Instalador-{#Version}
SetupIconFile=..\src\Ivranoq.Desktop\Tema\Ivranoq.ico
; Son los tamaños del área al 100, 125, 150, 200 y 250 % desde Inno Setup 6.6: con otros, la imagen se estira.
WizardSmallImageFile=asistente-58.png,asistente-77.png,asistente-97.png,asistente-124.png,asistente-159.png
UninstallDisplayIcon={app}\Ivranoq.exe
UninstallDisplayName=Ledger
WizardStyle=modern
; Inno no suma los archivos que llevan Check. Los bytes los calcula crear-instalador.ps1 con lo publicado.
ExtraDiskSpaceRequired={#Espacio}
; Sin esto, Aplicaciones instaladas suma ese espacio a lo instalado y muestra el doble.
UninstallDisplaySize={#Espacio}
Compression=lzma2/max
SolidCompression=yes
; Windows 10 versión 1607 o posterior, lo mínimo que pide .NET 10.
MinVersion=10.0.14393
ArchitecturesAllowed=x86compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Por defecto se instala solo para el usuario actual, sin pedir permiso de administrador; el instalador deja
; elegir "para todos los usuarios" si se quiere.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
; Con el programa abierto, instalar y desinstalar piden cerrarlo. El nombre es el de InstanciaUnica.cs.
AppMutex=Global\Ivranoq-abierto
; La 0.1.0 no crea ese nombre: al actualizarla, el programa abierto se detecta por sus archivos en uso.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

; Archivos que ya no se entregan. Se nombran uno por uno: aquí no van comodines.
[InstallDelete]
Type: files; Name: "{app}\PdfSharp.WPFonts.dll"
Type: files; Name: "{app}\Tema\Fuentes\LICENCIA-IBM-Plex.txt"
Type: files; Name: "{app}\Tema\Fuentes\LICENCIA-Bricolage-Grotesque.txt"
Type: dirifempty; Name: "{app}\Tema\Fuentes"
Type: dirifempty; Name: "{app}\Tema"

[Files]
Source: "..\artefactos\publicado\win-x64\*"; DestDir: "{app}"; Check: Is64BitInstallMode; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artefactos\publicado\win-x86\*"; DestDir: "{app}"; Check: not Is64BitInstallMode; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Ledger"; Filename: "{app}\Ivranoq.exe"
Name: "{autodesktop}\Ledger"; Filename: "{app}\Ivranoq.exe"; Tasks: escritorio

[Run]
Filename: "{app}\Ivranoq.exe"; Description: "Abrir Ledger"; Flags: nowait postinstall skipifsilent

[Messages]
spanish.FinishedLabel=Ledger quedó instalado. Sus datos y respaldos se guardan aparte y no se borran al actualizar ni al desinstalar el programa.
