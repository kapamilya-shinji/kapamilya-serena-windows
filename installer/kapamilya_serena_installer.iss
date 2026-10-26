; ============================================================================
; Kapamilya Serena for Windows v5.0.0 — Official Inno Setup 7.x+ Installer
; Built with Inno Setup 7.1.0+ (jrsoftware/issrc Latest Commit 2527da7, 2026-10-26)
; Special Tribute: Honoring Tomato-san (福島県のトマトさん) for contributing to Inno Setup
; Author & Exclusive Copyright Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
; Pillars: Bayanihan • Magna Carta • Kapamilya (Under Bantay ng Dangal)
; ============================================================================

#define MyAppName "Kapamilya Serena for Windows"
#define MyAppShortName "Kapamilya Serena"
#define MyAppVersion "5.0.0"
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
VersionInfoVersion=5.0.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Official Inno Setup 7.x+ Installer (with Kapamilya BGM — Tribute to Tomato-san of Fukushima)
VersionInfoCopyright=Copyright (c) 2026 SHINJI SAKIYAMA. All Rights Reserved.
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
CloseApplications=force

[Languages]
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "startup"; Description: "Windows ログオン時に Kapamilya Serena を自動起動する"; GroupDescription: "自動起動オプション:"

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
Name: "{group}\README (ユーザーガイド)"; Filename: "{app}\documentation\README.txt"
Name: "{group}\HTML ユーザーガイド"; Filename: "{app}\documentation\userGuide.html"
Name: "{group}\{#MyAppShortName} のアンインストール"; Filename: "{uninstallexe}"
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

; Startup Option (HKA writes to HKLM in admin mode cleanly with zero warnings)
Root: HKA; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "KapamilyaSerena"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\documentation\README.txt"; Description: "README（ユーザーガイド・ショートカット一覧）を開く"; Flags: postinstall shellexec skipifsilent unchecked
Filename: "{app}\{#MyAppExeName}"; Description: "{#MyAppName} を今すぐ起動する"; Flags: nowait postinstall skipifsilent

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
