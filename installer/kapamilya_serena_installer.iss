; ============================================================================
; Kapamilya Serena for Windows v5.2.0 — Official Inno Setup 7.x+ Installer
; Built with Inno Setup 7.1.0+ (jrsoftware/issrc Latest Commit 2527da7, 2026-10-26)
; 4-Language Selector Included: Japanese (ja), English (en), Tagalog (tl), Spanish (es)
; Special Tribute: Honoring Tomato-san (福島県のトマトさん) for contributing to Inno Setup
; Author & Exclusive Copyright Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
; Pillars: Bayanihan • Magna Carta • Kapamilya (Under Bantay ng Dangal)
; ============================================================================

#define MyAppName "Kapamilya Serena for Windows"
#define MyAppShortName "Kapamilya Serena"
#define MyAppVersion "5.2.0"
#define MyAppPublisher "SHINJI SAKIYAMA (Bayanihan • Magna Carta • Kapamilya)"
#define MyAppURL "https://kapamilya.gitlab.io"
#define MyAppExeName "KapamilyaSerena.exe"
#define MyAppUiAccessExeName "KapamilyaSerena_uiAccess.exe"
#define MyAppSlaveExeName "KapamilyaSerena_Slave.exe"

[Setup]
AppId={{8E94A321-7C45-4F91-B2A0-9D81C54E7001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppShortName}
AllowNoIcons=yes
LicenseFile=..\documentation\README.txt
OutputDir=..
OutputBaseFilename=Kapamilya-Serena-Windows-Setup
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
ShowLanguageDialog=yes
UsePreviousLanguage=no
VersionInfoVersion=5.0.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Official Inno Setup 7.x+ 4-Language Installer (JA/EN/TL/ES with Kapamilya BGM — Tribute to Tomato-san of Fukushima)
VersionInfoCopyright=Copyright (c) 2026 SHINJI SAKIYAMA. All Rights Reserved.
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
CloseApplications=force

[Languages]
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "tl"; MessagesFile: "Tagalog.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
ja.StartupTaskDesc=Windows ログオン時に Kapamilya Serena を自動起動する
en.StartupTaskDesc=Automatically start Kapamilya Serena when Windows logs on
tl.StartupTaskDesc=Awtomatikong buksan ang Kapamilya Serena pagka-log in sa Windows
es.StartupTaskDesc=Iniciar Kapamilya Serena automáticamente al iniciar sesión en Windows

ja.StartupGroupDesc=自動起動オプション:
en.StartupGroupDesc=Auto-Start Options:
tl.StartupGroupDesc=Opsyon sa Awtomatikong Pagbukas:
es.StartupGroupDesc=Opciones de inicio automático:

ja.ReadmeShortcut=README (ユーザーガイド)
en.ReadmeShortcut=README (User Guide)
tl.ReadmeShortcut=README (Gabay sa Gumagamit)
es.ReadmeShortcut=README (Guía del Usuario)

ja.HtmlGuideShortcut=HTML ユーザーガイド
en.HtmlGuideShortcut=HTML User Guide
tl.HtmlGuideShortcut=HTML na Gabay sa Gumagamit
es.HtmlGuideShortcut=Guía del Usuario en HTML

ja.OpenReadmePostInstall=README（ユーザーガイド・ショートカット一覧）を開く
en.OpenReadmePostInstall=Open README (User Guide & Shortcut Reference)
tl.OpenReadmePostInstall=Buksan ang README (Gabay sa Gumagamit at Listahan ng Shortcut)
es.OpenReadmePostInstall=Abrir README (Guía del Usuario y Atajos)

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startup"; Description: "{cm:StartupTaskDesc}"; GroupDescription: "{cm:StartupGroupDesc}"

[Files]
; Kapamilya Installer BGM extracted into temporary folder on launch
Source: "..\waves\kapamilya_installer_music.wav"; Flags: dontcopy

; 1. Root Core Executables & Metadata
Source: "..\{#MyAppExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\{#MyAppUiAccessExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\{#MyAppSlaveExeName}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\version.txt"; DestDir: "{app}"; Flags: ignoreversion

; 2. Documentation Hierarchy
Source: "..\documentation\README.txt"; DestDir: "{app}\documentation"; Flags: ignoreversion
Source: "..\documentation\userGuide.html"; DestDir: "{app}\documentation"; Flags: ignoreversion

; 3. Waves Hierarchy (Kapamilya Installer Music & Tagalog Greetings)
Source: "..\waves\kapamilya_installer_music.wav"; DestDir: "{app}\waves"; Flags: ignoreversion
Source: "..\waves\tagalog_startup.wav"; DestDir: "{app}\waves"; Flags: ignoreversion
Source: "..\waves\tagalog_shutdown.wav"; DestDir: "{app}\waves"; Flags: ignoreversion
Source: "..\waves\tagalog_lock.wav"; DestDir: "{app}\waves"; Flags: ignoreversion

; 4. Dictionary Hierarchy (JIS X 0208 Offline Kanji Dictionary)
Source: "..\dic\kanji_dic.txt"; DestDir: "{app}\dic"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\{#MyAppShortName} (UI Access / Secure Desktop)"; Filename: "{app}\{#MyAppUiAccessExeName}"; WorkingDir: "{app}"
Name: "{group}\{cm:ReadmeShortcut}"; Filename: "{app}\documentation\README.txt"
Name: "{group}\{cm:HtmlGuideShortcut}"; Filename: "{app}\documentation\userGuide.html"
Name: "{group}\{cm:UninstallProgram,{#MyAppShortName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
; Windows Ease of Access / Assistive Technology (Secure Desktop & Winlogon Support)
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; Flags: uninsdeletekey
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "ATExe"; ValueData: "{#MyAppUiAccessExeName}"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "ApplicationName"; ValueData: "{#MyAppName}"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "Description"; ValueData: "Kapamilya Serena Native Windows AI Screen Reader (Secure Desktop, UAC, Deep UIA/MSAA Hierarchy, EmbeddingGemma 2 + Gemma 4)"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "Profile"; ValueData: "<ApplicationProfile><AT name=""KapamilyaSerena""/></ApplicationProfile>"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "SimpleProfile"; ValueData: "KapamilyaSerena"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "StartExe"; ValueData: "{app}\{#MyAppUiAccessExeName}"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "StartParams"; ValueData: ""
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: string; ValueName: "TerminateOnDesktopSwitch"; ValueData: "0"
Root: HKLM; Subkey: "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"; ValueType: dword; ValueName: "CopySettingsToLockedDesktop"; ValueData: "1"

; Save selected installer language (ja / en / tl / es) for the application
Root: HKA; Subkey: "Software\KapamilyaSerena"; ValueType: string; ValueName: "Language"; ValueData: "{language}"; Flags: uninsdeletekey

; Startup Option (HKA writes to HKLM in admin mode cleanly with zero warnings)
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "KapamilyaSerena"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\documentation\README.txt"; Description: "{cm:OpenReadmePostInstall}"; Flags: postinstall shellexec skipifsilent unchecked
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
function PlaySoundW(pszSound: string; hmod: THandle; fdwSound: DWORD): BOOL;
  external 'PlaySoundW@winmm.dll stdcall';

procedure InitializeWizard();
begin
  ExtractTemporaryFile('kapamilya_installer_music.wav');
  // SND_FILENAME ($00020000) or SND_ASYNC ($0001) or SND_LOOP ($0008) = $00020009
  PlaySoundW(ExpandConstant('{tmp}\kapamilya_installer_music.wav'), 0, $00020009);
end;

procedure DeinitializeSetup();
begin
  PlaySoundW('', 0, 0);
end;
