; ============================================================================
; Kapamilya Serena for Windows v5.4.0 — Official Inno Setup 7.x+ Installer
; Built with Inno Setup 7.1.0+ (jrsoftware/issrc Latest Commit 2527da7, 2026-10-26)
; 4-Language Selector Included: Japanese (ja), English (en), Tagalog (tl), Spanish (es)
; Special Tribute: Honoring Tomato-san (福島県のトマトさん) for contributing to Inno Setup
; Author & Exclusive Copyright Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
; Pillars: Bayanihan • Magna Carta • Kapamilya (Under Bantay ng Dangal)
; ============================================================================

#define MyAppName "Kapamilya Serena for Windows"
#define MyAppShortName "Kapamilya Serena"
#define MyAppVersion "5.7.0"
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
VersionInfoVersion=5.7.0.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} Official Inno Setup 7.x+ 5-Language Accessible Installer (JA/EN/TL/CEB/ES with Single-Play Kapamilya BGM — Tribute to Tomato-san of Fukushima)
VersionInfoCopyright=Copyright (c) 2026 SHINJI SAKIYAMA. All Rights Reserved.
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
CloseApplications=no

[Languages]
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "tl"; MessagesFile: "Tagalog.isl"
Name: "ceb"; MessagesFile: "Cebuano.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
ja.StartupTaskDesc=Windows ログオン時に Kapamilya Serena を自動起動する
en.StartupTaskDesc=Automatically start Kapamilya Serena when Windows logs on
tl.StartupTaskDesc=Awtomatikong buksan ang Kapamilya Serena pagka-log in sa Windows
ceb.StartupTaskDesc=Awtomatikong ablihan ang Kapamilya Serena pag-log in sa Windows
es.StartupTaskDesc=Iniciar Kapamilya Serena automáticamente al iniciar sesión en Windows

ja.StartupGroupDesc=自動起動オプション:
en.StartupGroupDesc=Auto-Start Options:
tl.StartupGroupDesc=Opsyon sa Awtomatikong Pagbukas:
ceb.StartupGroupDesc=Opsyon sa Awtomatikong Pag-abli:
es.StartupGroupDesc=Opciones de inicio automático:

ja.ReadmeShortcut=README (ユーザーガイド)
en.ReadmeShortcut=README (User Guide)
tl.ReadmeShortcut=README (Gabay sa Gumagamit)
ceb.ReadmeShortcut=README (Giya sa Tiggamit)
es.ReadmeShortcut=README (Guía del Usuario)

ja.HtmlGuideShortcut=HTML ユーザーガイド
en.HtmlGuideShortcut=HTML User Guide
tl.HtmlGuideShortcut=HTML na Gabay sa Gumagamit
ceb.HtmlGuideShortcut=HTML nga Giya sa Tiggamit
es.HtmlGuideShortcut=Guía del Usuario en HTML

ja.OpenReadmePostInstall=README（ユーザーガイド・ショートカット一覧）を開く
en.OpenReadmePostInstall=Open README (User Guide & Shortcut Reference)
tl.OpenReadmePostInstall=Buksan ang README (Gabay sa Gumagamit at Listahan ng Shortcut)
ceb.OpenReadmePostInstall=Ablihi ang README (Giya sa Tiggamit ug Listahan sa Shortcut)
es.OpenReadmePostInstall=Abrir README (Guía del Usuario y Atajos)

ja.MuteBgmBtn=BGMを止める (&M)
en.MuteBgmBtn=Stop BGM (&M)
tl.MuteBgmBtn=Ihinto ang BGM (&M)
ceb.MuteBgmBtn=Undangon ang BGM (&M)
es.MuteBgmBtn=Detener BGM (&M)

ja.BgmStoppedCaption=BGM 消音済み
en.BgmStoppedCaption=BGM Muted
tl.BgmStoppedCaption=Naka-mute na ang BGM
ceb.BgmStoppedCaption=Naka-mute na ang BGM
es.BgmStoppedCaption=BGM Silenciado

ja.PageWelcome=[画面 1/6: セットアップへようこそ — 次へボタンを押してください]
en.PageWelcome=[Step 1/6: Welcome to Setup — Press Next to continue]
tl.PageWelcome=[Hakbang 1/6: Maligayang Pagdating — Pindutin ang Susunod]
ceb.PageWelcome=[Lakang 1/6: Maayong Pag-abot — Pindota ang Sunod]
es.PageWelcome=[Paso 1/6: Bienvenido — Presione Siguiente]

ja.PageLicense=[画面 2/6: 使用許諾契約の確認 — 同意するラジオボタンを選んで次へ]
en.PageLicense=[Step 2/6: License Agreement — Select I Accept and press Next]
tl.PageLicense=[Hakbang 2/6: Kasunduan sa Lisensya — Piliin ang Tinatanggap ko at Susunod]
ceb.PageLicense=[Lakang 2/6: Kasabutan sa Lisensya — Pilia ang Gidawat nako ug Sunod]
es.PageLicense=[Paso 2/6: Acuerdo de Licencia — Seleccione Acepto y Siguiente]

ja.PageSelectDir=[画面 3/6: インストール先フォルダの選択 — そのまま次へで標準フォルダへ]
en.PageSelectDir=[Step 3/6: Select Destination Folder — Press Next for default folder]
tl.PageSelectDir=[Hakbang 3/6: Piliin ang Folder — Pindutin ang Susunod]
ceb.PageSelectDir=[Lakang 3/6: Pilia ang Folder — Pindota ang Sunod]
es.PageSelectDir=[Paso 3/6: Carpeta de Destino — Presione Siguiente]

ja.PageSelectGroup=[画面 4/6: スタートメニューフォルダの選択 — そのまま次へ]
en.PageSelectGroup=[Step 4/6: Select Start Menu Folder — Press Next]
tl.PageSelectGroup=[Hakbang 4/6: Start Menu Folder — Pindutin ang Susunod]
ceb.PageSelectGroup=[Lakang 4/6: Start Menu Folder — Pindota ang Sunod]
es.PageSelectGroup=[Paso 4/6: Carpeta del Menú Inicio — Presione Siguiente]

ja.PageSelectTasks=[画面 5/6: 追加タスク（デスクトップアイコン・自動起動）の選択 — スペースで切替、次へ]
en.PageSelectTasks=[Step 5/6: Select Additional Tasks (Desktop Icon & Auto-Start) — Space to toggle, Next]
tl.PageSelectTasks=[Hakbang 5/6: Karagdagang Gawain (Icon at Auto-Start) — Space upang pumili, Susunod]
ceb.PageSelectTasks=[Lakang 5/6: Dugang nga Buluhaton (Icon ug Auto-Start) — Space aron pilion, Sunod]
es.PageSelectTasks=[Paso 5/6: Tareas Adicionales (Icono e Inicio Automático) — Espacio para marcar, Siguiente]

ja.PageReady=[画面 6/6: インストール準備完了 — インストールボタンを押すと開始します]
en.PageReady=[Step 6/6: Ready to Install — Press Install button to begin]
tl.PageReady=[Hakbang 6/6: Handa nang I-install — Pindutin ang I-install]
ceb.PageReady=[Lakang 6/6: Andam na sa Pag-instalar — Pindota ang I-instalar]
es.PageReady=[Paso 6/6: Listo para Instalar — Presione Instalar]

ja.PageInstalling=[インストール実行中 — しばらくお待ちください]
en.PageInstalling=[Installing — Please wait]
tl.PageInstalling=[Nag-i-install — Pakihintay]
ceb.PageInstalling=[Nag-instalar — Palihog paghulat]
es.PageInstalling=[Instalando — Por favor espere]

ja.PageFinished=[インストール完了 — 完了ボタンを押すと終了します]
en.PageFinished=[Setup Completed — Press Finish button to exit]
tl.PageFinished=[Tapos na ang Pag-install — Pindutin ang Tapusin]
ceb.PageFinished=[Human na ang Pag-instalar — Pindota ang Humanon]
es.PageFinished=[Instalación Completada — Presione Finalizar]

[Dirs]
Name: "{app}"
Name: "{app}\documentation"
Name: "{app}\waves"
Name: "{app}\dic"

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
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; HotKey: "ctrl+alt+k"
Name: "{group}\{#MyAppShortName} (UI Access - Secure Desktop)"; Filename: "{app}\{#MyAppUiAccessExeName}"; WorkingDir: "{app}"
Name: "{group}\{cm:ReadmeShortcut}"; Filename: "{app}\documentation\README.txt"; WorkingDir: "{app}\documentation"
Name: "{group}\{cm:HtmlGuideShortcut}"; Filename: "{app}\documentation\userGuide.html"; WorkingDir: "{app}\documentation"
Name: "{group}\{cm:UninstallProgram,{#MyAppShortName}}"; Filename: "{uninstallexe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon; HotKey: "ctrl+alt+k"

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
Filename: "{app}\documentation\README.txt"; WorkingDir: "{app}\documentation"; Description: "{cm:OpenReadmePostInstall}"; Flags: postinstall shellexec skipifsilent unchecked
Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  MuteBgmButton: TNewButton;

function PlaySoundW(pszSound: string; hmod: THandle; fdwSound: DWORD): BOOL;
  external 'PlaySoundW@winmm.dll stdcall';

procedure OnMuteBgmClick(Sender: TObject);
begin
  PlaySoundW('', 0, 0);
  if MuteBgmButton <> nil then
  begin
    MuteBgmButton.Caption := CustomMessage('BgmStoppedCaption');
    MuteBgmButton.Enabled := False;
  end;
end;

procedure InitializeWizard();
begin
  ExtractTemporaryFile('kapamilya_installer_music.wav');
  // SND_FILENAME ($00020000) or SND_ASYNC ($0001) = $00020001 (Play ONCE, NO loop!)
  PlaySoundW(ExpandConstant('{tmp}\kapamilya_installer_music.wav'), 0, $00020001);

  // Create accessible Stop/Mute BGM button on bottom bar (Alt+M)
  MuteBgmButton := TNewButton.Create(WizardForm);
  MuteBgmButton.Parent := WizardForm;
  MuteBgmButton.Left := WizardForm.ClientWidth - WizardForm.CancelButton.Left;
  MuteBgmButton.Top := WizardForm.CancelButton.Top;
  MuteBgmButton.Width := WizardForm.CancelButton.Width + 24;
  MuteBgmButton.Height := WizardForm.CancelButton.Height;
  MuteBgmButton.Caption := CustomMessage('MuteBgmBtn');
  MuteBgmButton.OnClick := @OnMuteBgmClick;

  // Accessible hints for screen readers on wizard controls
  WizardForm.LicenseMemo.Hint := CustomMessage('PageLicense');
  WizardForm.LicenseMemo.ShowHint := True;
  WizardForm.DirEdit.Hint := CustomMessage('PageSelectDir');
  WizardForm.DirEdit.ShowHint := True;
  WizardForm.GroupEdit.Hint := CustomMessage('PageSelectGroup');
  WizardForm.GroupEdit.ShowHint := True;
  WizardForm.TasksList.Hint := CustomMessage('PageSelectTasks');
  WizardForm.TasksList.ShowHint := True;
  WizardForm.ReadyMemo.Hint := CustomMessage('PageReady');
  WizardForm.ReadyMemo.ShowHint := True;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  StepTitle: string;
begin
  case CurPageID of
    wpWelcome: StepTitle := CustomMessage('PageWelcome');
    wpLicense: StepTitle := CustomMessage('PageLicense');
    wpSelectDir: StepTitle := CustomMessage('PageSelectDir');
    wpSelectProgramGroup: StepTitle := CustomMessage('PageSelectGroup');
    wpSelectTasks: StepTitle := CustomMessage('PageSelectTasks');
    wpReady: StepTitle := CustomMessage('PageReady');
    wpInstalling: StepTitle := CustomMessage('PageInstalling');
    wpFinished: StepTitle := CustomMessage('PageFinished');
  else
    StepTitle := '';
  end;

  if StepTitle <> '' then
    WizardForm.Caption := '{#MyAppName} v{#MyAppVersion} — ' + StepTitle;
end;

procedure DeinitializeSetup();
begin
  PlaySoundW('', 0, 0);
end;
