; Instalador de Ledger (Inno Setup 6). Se compila con instalador\crear-instalador.ps1, que publica antes las dos
; versiones del programa y le pasa la versión con /DVersion=...
;
; Un solo instalador para cualquier Windows 10 u 11:
;   - Windows de 64 bits (Intel/AMD, y también Windows 11 en ARM, que ejecuta programas x64): versión x64.
;   - Windows de 32 bits (y Windows 10 en ARM, que solo ejecuta programas x86): versión x86.
; Las dos versiones son autocontenidas: traen .NET adentro y no hay que instalar nada más.

#ifndef Version
  #define Version "0.1.0"
#endif

[Setup]
AppId={{07E09C90-5ADF-425E-A1E9-7F1E71F1B455}
AppName=Ledger
AppVersion={#Version}
AppVerName=Ledger {#Version}
AppPublisher=Ledger
DefaultDirName={autopf}\Ledger
DefaultGroupName=Ledger
DisableProgramGroupPage=yes
; Los datos no van en la carpeta del programa sino en la del usuario (AppData\Local\Ledger): actualizar o
; desinstalar no los toca.
OutputDir=..\artefactos\instalador
OutputBaseFilename=Ledger-Instalador-{#Version}
SetupIconFile=..\src\Ledger.Desktop\Tema\Ledger.ico
UninstallDisplayIcon={app}\Ledger.exe
UninstallDisplayName=Ledger
WizardStyle=modern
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
; Si el programa está abierto al actualizar, el instalador pide cerrarlo.
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "..\artefactos\publicado\win-x64\*"; DestDir: "{app}"; Check: Is64BitInstallMode; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\artefactos\publicado\win-x86\*"; DestDir: "{app}"; Check: not Is64BitInstallMode; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Ledger"; Filename: "{app}\Ledger.exe"
Name: "{autodesktop}\Ledger"; Filename: "{app}\Ledger.exe"; Tasks: escritorio

[Run]
Filename: "{app}\Ledger.exe"; Description: "Abrir Ledger"; Flags: nowait postinstall skipifsilent

[Messages]
spanish.FinishedLabel=Ledger quedó instalado. Sus datos y respaldos se guardan aparte y no se borran al actualizar ni al desinstalar el programa.
