; CRMLight Inno Setup Script
; Version 1.0.0
; This script creates a Windows installer for CRMLight

#define MyAppName "CRMLight"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Cool Runners Loulé"
#define MyAppURL "https://github.com/jorgebaptista/crm-light"
#define MyAppExeName "CRMLight.exe"
#define MyAppDescription "Customer Relationship Management for Running Clubs"

[Setup]
; NOTE: The value of AppId uniquely identifies this application
AppId={{C4E5D8A2-9F1B-4C3D-8E2A-1B5C6D7E8F9A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
AllowNoIcons=yes
; LicenseFile=..\LICENSE
OutputDir=output
OutputBaseFilename=CRMLight-Setup-v{#MyAppVersion}-x64
SetupIconFile=..\CRMLight\Resources\AppIcon\appicon.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}
DisableProgramGroupPage=yes
DisableWelcomePage=no

[Languages]
Name: "portuguese"; MessagesFile: "compiler:Languages\Portuguese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "portuguesebrazilian"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
; Portuguese (Portugal)
portuguese.LaunchAfterInstall=Iniciar o CRMLight agora
portuguese.RequiresWindows10=Esta aplicação requer o Windows 10 versão 1809 (compilação 17763) ou superior.%n%nPor favor, atualize o seu Windows para continuar.
portuguese.AppDescription=Sistema de gestão de relações com clientes para clubes desportivos

; English
english.LaunchAfterInstall=Launch CRMLight now
english.RequiresWindows10=This application requires Windows 10 version 1809 (build 17763) or later.%n%nPlease update your Windows to continue.
english.AppDescription=Customer Relationship Management for Running Clubs

; Portuguese (Brazil)
portuguesebrazilian.LaunchAfterInstall=Iniciar o CRMLight agora
portuguesebrazilian.RequiresWindows10=Este aplicativo requer o Windows 10 versão 1809 (compilação 17763) ou superior.%n%nPor favor, atualize seu Windows para continuar.
portuguesebrazilian.AppDescription=Sistema de gestão de relacionamento com clientes para clubes esportivos

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode

[Files]
; NOTE: Don't use "Flags: ignoreversion" on any shared system files
Source: "..\CRMLight\bin\Release\net9.0-windows10.0.19041.0\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Icon file
Source: "..\CRMLight\Resources\AppIcon\appicon.ico"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: quicklaunchicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchAfterInstall}"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  Version: TWindowsVersion;
begin
  GetWindowsVersionEx(Version);
  
  // Check for Windows 10 version 1809 or later (build 17763)
  if (Version.Major < 10) or ((Version.Major = 10) and (Version.Build < 17763)) then
  begin
    MsgBox(ExpandConstant('{cm:RequiresWindows10}'), mbError, MB_OK);
    Result := False;
  end
  else
    Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  LanguageCode: String;
begin
  if CurStep = ssPostInstall then
  begin
    // Map Inno Setup language to culture code
    case ActiveLanguage of
      'portuguese': LanguageCode := 'pt-PT';
      'portuguesebrazilian': LanguageCode := 'pt-BR';
      'english': LanguageCode := 'en-US';
    else
      LanguageCode := 'pt-PT'; // Default to Portuguese (Portugal)
    end;
    
    // Save language preference to registry for app to read
    RegWriteStringValue(HKCU, 'Software\CRMLight', 'Language', LanguageCode);
  end;
end;

; User data (database, backups) is intentionally preserved during uninstall
; Uncomment the [UninstallDelete] section below if you want to delete all user data on uninstall:
; [UninstallDelete]
; Type: filesandordirs; Name: "{localappdata}\CRMLight"
