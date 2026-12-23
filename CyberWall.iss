; Script generated for CyberWall
; Windows Filtering Platform Application Firewall
; Built by CyberGems (https://cybergems.org)

; Isolated installer tests can override these identifiers before including this
; script, so the real setup flow runs without touching production paths or keys.
#ifndef AppName
#define AppName "CyberWall"
#endif
#ifndef AppId
#define AppId "{{C8B1E9A4-5A2C-4F71-9F3D-7E8B8B8B8B8B}"
#endif
#ifndef TaskName
#define TaskName "CyberWall"
#endif
#ifndef RecoveryTaskName
#define RecoveryTaskName "CyberWall Recovery"
#endif
#ifndef RunValueName
#define RunValueName "CyberWall"
#endif
#ifndef MutexName
#define MutexName "Global\CyberWall_SingleInstance_Mutex"
#endif
#ifndef ServiceName
#define ServiceName "CyberWall"
#endif
#define AppPublisher "CyberGems"
#define AppURL "https://cybergems.org"
#define AppDescription "Choose which apps can connect, review new connections and keep the rules that work."
#define AppExeName "CyberWall.exe"

[Setup]
; A literal brace is escaped as {{, so the closing brace must be single. Every
; build up to 2.6.x wrote two, which named the uninstall key "{...}}_is1" and
; would have left that key behind forever once corrected. [Registry] deletes it.
AppId={#AppId}
AppName={#AppName}
AppVersion={#AppVersion}
; Without this, Setup builds the display name from the localized NameAndVersion
; message, so the same app reads "CyberWall versión v2.8.0" on a Spanish install
; and "CyberWall version v2.8.0" on an English one. The version has its own
; column in Settings > Apps; the name does not need to repeat it.
AppVerName={#AppName}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}
AppComments={#AppDescription}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
OutputDir=.
OutputBaseFilename=CyberWall-Setup-{#AppVersion}
SetupIconFile=.\src\CyberWall.UI\Assets\CyberWall.ico
; Without this, Inno leaves DisplayIcon empty and Windows shows a generic icon in Apps.
UninstallDisplayIcon={app}\CyberWall.exe,0
WizardSmallImageFile=.\installer\installerWizardSmall.bmp
WizardImageFile=.\installer\installerWizard.bmp
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Languages]
; The six languages the application ships. scripts/check-i18n.ps1 fails when this
; list and src/CyberWall.Common/I18n/Languages.cs disagree.
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"
Name: "brazilianportuguese"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
english.CreateShortcutGroup=Create shortcuts:
english.CyberWallShortcut=CyberWall (Firewall)
english.OptionsGroup=Options:
english.RunAtStartup=Run CyberWall when Windows starts
english.CloseBeforeUninstall=CyberWall is still running. Choose Exit from the CyberWall icon menu in the notification area, then click Retry.
english.StopServiceBeforeUninstall=The CyberWall Firewall service is still running. Stop it in the Windows Services app, then click Retry.
english.ServiceStatusUnknownBeforeUninstall=The uninstaller could not verify that the CyberWall Firewall service has stopped. Check its status in the Windows Services app, then click Retry.

spanish.CreateShortcutGroup=Crear accesos directos:
spanish.CyberWallShortcut=CyberWall (Firewall)
spanish.OptionsGroup=Opciones:
spanish.RunAtStartup=Ejecutar CyberWall al iniciar Windows
spanish.CloseBeforeUninstall=CyberWall sigue abierto. Elige Salir en el menú del icono de CyberWall en la bandeja del sistema y haz clic en Reintentar.
spanish.StopServiceBeforeUninstall=El servicio CyberWall Firewall sigue en ejecución. Detenlo en la aplicación Servicios de Windows y haz clic en Reintentar.
spanish.ServiceStatusUnknownBeforeUninstall=El desinstalador no pudo comprobar que el servicio CyberWall Firewall se haya detenido. Revisa su estado en la aplicación Servicios de Windows y haz clic en Reintentar.

german.CreateShortcutGroup=Verknüpfungen erstellen:
german.CyberWallShortcut=CyberWall (Firewall)
german.OptionsGroup=Optionen:
german.RunAtStartup=CyberWall beim Windows-Start ausführen
german.CloseBeforeUninstall=CyberWall läuft noch. Wähle Beenden im Menü des CyberWall-Symbols im Infobereich und klicke dann auf Wiederholen.
german.StopServiceBeforeUninstall=Der Dienst CyberWall Firewall läuft noch. Beende ihn in der Windows-App „Dienste“ und klicke dann auf Wiederholen.
german.ServiceStatusUnknownBeforeUninstall=Das Deinstallationsprogramm konnte nicht prüfen, ob der Dienst CyberWall Firewall beendet ist. Prüfe den Status in der Windows-App „Dienste“ und klicke dann auf Wiederholen.

french.CreateShortcutGroup=Créer les raccourcis :
french.CyberWallShortcut=CyberWall (pare-feu)
french.OptionsGroup=Options :
french.RunAtStartup=Lancer CyberWall au démarrage de Windows
french.CloseBeforeUninstall=CyberWall est toujours en cours d'exécution. Choisis Quitter dans le menu de l'icône CyberWall de la zone de notification, puis clique sur Réessayer.
french.StopServiceBeforeUninstall=Le service CyberWall Firewall est toujours en cours d'exécution. Arrête-le dans l'application Services de Windows, puis clique sur Réessayer.
french.ServiceStatusUnknownBeforeUninstall=Le programme de désinstallation n'a pas pu vérifier que le service CyberWall Firewall est arrêté. Vérifie son état dans l'application Services de Windows, puis clique sur Réessayer.

italian.CreateShortcutGroup=Crea collegamenti:
italian.CyberWallShortcut=CyberWall (firewall)
italian.OptionsGroup=Opzioni:
italian.RunAtStartup=Avvia CyberWall all'avvio di Windows
italian.CloseBeforeUninstall=CyberWall è ancora in esecuzione. Scegli Esci dal menu dell'icona CyberWall nell'area di notifica, poi fai clic su Riprova.
italian.StopServiceBeforeUninstall=Il servizio CyberWall Firewall è ancora in esecuzione. Arrestalo nell'app Servizi di Windows, poi fai clic su Riprova.
italian.ServiceStatusUnknownBeforeUninstall=Il programma di disinstallazione non ha potuto verificare che il servizio CyberWall Firewall sia arrestato. Controlla lo stato nell'app Servizi di Windows, poi fai clic su Riprova.

brazilianportuguese.CreateShortcutGroup=Criar atalhos:
brazilianportuguese.CyberWallShortcut=CyberWall (firewall)
brazilianportuguese.OptionsGroup=Opções:
brazilianportuguese.RunAtStartup=Executar o CyberWall ao iniciar o Windows
brazilianportuguese.CloseBeforeUninstall=O CyberWall ainda está em execução. Escolha Sair no menu do ícone do CyberWall na área de notificação e clique em Tentar novamente.
brazilianportuguese.StopServiceBeforeUninstall=O serviço CyberWall Firewall ainda está em execução. Pare-o no aplicativo Serviços do Windows e clique em Tentar novamente.
brazilianportuguese.ServiceStatusUnknownBeforeUninstall=O desinstalador não conseguiu verificar se o serviço CyberWall Firewall foi interrompido. Verifique o status no aplicativo Serviços do Windows e clique em Tentar novamente.


[Tasks]
Name: "desktopicon"; Description: "{cm:CyberWallShortcut}"; GroupDescription: "{cm:CreateShortcutGroup}"
Name: "startup"; Description: "{cm:RunAtStartup}"; GroupDescription: "{cm:OptionsGroup}"; Flags: unchecked

[Files]
Source: ".\publish-win64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; Builds before 2.6.0 created a CyberWall folder holding the app link and an
; uninstall link. The current script writes a single root shortcut, so without
; this the old folder survives the upgrade and the app appears twice. The folder
; name is ours, so it goes whole.
Type: filesandordirs; Name: "{commonprograms}\{#AppName}"
Type: filesandordirs; Name: "{userprograms}\{#AppName}"

[Icons]
; A single entry at the root of Programs, named exactly the product name. The
; icon comes from the executable, which already embeds it.
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon
; Startup uses a Task Scheduler entry so the app can start elevated without a UAC prompt

[Registry]
#ifndef IsolatedInstallerTest
; Uninstall key written by builds whose AppId ended in "}}". Setup writes the
; corrected key on its own; this removes the old one so Settings > Apps never
; shows the app twice. A literal brace in a subkey is escaped as {{, so the
; double closing brace below is the old name, not a typo.
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{{C8B1E9A4-5A2C-4F71-9F3D-7E8B8B8B8B8B}}_is1"; ValueType: none; Flags: deletekey
#endif
; Clean up any legacy AppCompatFlags from older installers that forced HIGHDPIAWARE (locks app to System 96 DPI)
Root: HKLM; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"; ValueType: none; ValueName: "{app}\{#AppExeName}"; Flags: deletevalue uninsdeletevalue
Root: HKCU; Subkey: "Software\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers"; ValueType: none; ValueName: "{app}\{#AppExeName}"; Flags: deletevalue uninsdeletevalue

[Run]
; The startup task and the self-allow firewall rules are created by the application:
; spawning schtasks.exe or netsh.exe from the installer is what makes heuristic
; engines read the setup as a dropper.
Filename: "{app}\{#AppExeName}"; Parameters: "--register-startup"; Tasks: startup; Flags: runhidden
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall shellexec runascurrentuser skipifsilent

[UninstallRun]
#ifndef IsolatedInstallerTest
; Restore the firewall policy first: the app may have left the machine in default-deny.
Filename: "netsh"; Parameters: "advfirewall set allprofiles firewallpolicy blockinbound,allowoutbound"; Flags: runhidden; RunOnceId: "RestoreFirewallPolicy"
#endif
Filename: "schtasks"; Parameters: "/delete /tn ""{#TaskName}"" /f"; Flags: runhidden; RunOnceId: "RemoveStartupTask"
Filename: "schtasks"; Parameters: "/delete /tn ""{#RecoveryTaskName}"" /f"; Flags: runhidden; RunOnceId: "RemoveRecoveryTask"
#ifndef IsolatedInstallerTest
Filename: "powershell.exe"; Parameters: "-NoProfile -NonInteractive -WindowStyle Hidden -Command ""Get-NetFirewallRule -DisplayName 'CyberWall-*' -ErrorAction SilentlyContinue | Remove-NetFirewallRule -ErrorAction SilentlyContinue"""; Flags: runhidden; RunOnceId: "RemoveFirewallRules"
#endif

[UninstallDelete]
; Removes the folder left by a pre-2.6.0 build. The current layout creates only
; a root shortcut, so the folder can only be residue.
Type: filesandordirs; Name: "{commonprograms}\{#AppName}"
Type: filesandordirs; Name: "{userprograms}\{#AppName}"

[Code]
const
  SC_MANAGER_CONNECT = 1;
  SERVICE_QUERY_STATUS = 4;
  SERVICE_STOPPED = 1;
  ERROR_SERVICE_DOES_NOT_EXIST = 1060;

type
  TServiceStatus = record
    ServiceType: Cardinal;
    CurrentState: Cardinal;
    ControlsAccepted: Cardinal;
    Win32ExitCode: Cardinal;
    ServiceSpecificExitCode: Cardinal;
    CheckPoint: Cardinal;
    WaitHint: Cardinal;
  end;

function OpenSCManager(MachineName, DatabaseName: LongWord; DesiredAccess: Cardinal): THandle;
  external 'OpenSCManagerW@advapi32.dll stdcall uninstallonly';
function OpenService(Manager: THandle; ServiceName: String; DesiredAccess: Cardinal): THandle;
  external 'OpenServiceW@advapi32.dll stdcall uninstallonly';
function QueryServiceStatus(Service: THandle; var Status: TServiceStatus): Integer;
  external 'QueryServiceStatus@advapi32.dll stdcall uninstallonly';
function CloseServiceHandle(Handle: THandle): Integer;
  external 'CloseServiceHandle@advapi32.dll stdcall uninstallonly';

function CyberWallServiceState: Cardinal;
var
  Manager, Service: THandle;
  Status: TServiceStatus;
  ErrorCode: Integer;
begin
  { Zero means the status could not be verified. }
  Result := 0;
  Manager := OpenSCManager(0, 0, SC_MANAGER_CONNECT);
  if Manager = 0 then
  begin
    Log('Could not open the Service Control Manager. Error ' + IntToStr(DLLGetLastError));
    Exit;
  end;

  try
    Service := OpenService(Manager, '{#ServiceName}', SERVICE_QUERY_STATUS);
    if Service = 0 then
    begin
      ErrorCode := DLLGetLastError;
      if ErrorCode = ERROR_SERVICE_DOES_NOT_EXIST then
        Result := SERVICE_STOPPED
      else
        Log('Could not open the CyberWall service. Error ' + IntToStr(ErrorCode));
      Exit;
    end;

    try
      if QueryServiceStatus(Service, Status) <> 0 then
        Result := Status.CurrentState
      else
        Log('Could not query the CyberWall service. Error ' + IntToStr(DLLGetLastError));
    finally
      CloseServiceHandle(Service);
    end;
  finally
    CloseServiceHandle(Manager);
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  BlockMessage: String;
  ServiceState: Cardinal;
begin
  if CurUninstallStep <> usUninstall then
    Exit;

  { Older builds and the per-user fallback used a Run value; remove both hives
    so no dead registration survives the uninstall of the scheduled task. }
  RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunValueName}');
  RegDeleteValue(HKLM, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunValueName}');

  { Wait for the desktop app and the optional service before running firewall cleanup. }
  while True do
  begin
    if CheckForMutexes('{#MutexName}') then
      BlockMessage := CustomMessage('CloseBeforeUninstall')
    else
    begin
      ServiceState := CyberWallServiceState;
      if ServiceState = SERVICE_STOPPED then
        Exit;
      if ServiceState = 0 then
        BlockMessage := CustomMessage('ServiceStatusUnknownBeforeUninstall')
      else
        BlockMessage := CustomMessage('StopServiceBeforeUninstall');
    end;

    Log(BlockMessage);
    if UninstallSilent then
      Abort;
    if MsgBox(BlockMessage, mbInformation, MB_RETRYCANCEL) <> IDRETRY then
      Abort;
  end;
end;
