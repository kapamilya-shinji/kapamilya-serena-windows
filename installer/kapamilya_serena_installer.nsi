; ============================================================================
; Kapamilya Serena for Windows v5.0.0 — Official NSIS Installer Script
; Nullsoft Scriptable Install System (NSIS v3.13)
; Author & Exclusive Copyright Owner: SHINJI SAKIYAMA (shinjisakiyama@gmail.com)
; Pillars: Bayanihan • Magna Carta • Kapamilya
; ============================================================================

Unicode True
!include "MUI2.nsh"
!include "x64.nsh"

!define APP_NAME "Kapamilya Serena for Windows"
!define APP_SHORT_NAME "Kapamilya Serena"
!define APP_VERSION "5.0.0"
!define APP_PUBLISHER "SHINJI SAKIYAMA (Bayanihan • Magna Carta • Kapamilya)"
!define APP_URL "https://kapamilya.gitlab.io"
!define APP_EXE "KapamilyaSerena.exe"
!define APP_UIACCESS_EXE "KapamilyaSerena_uiAccess.exe"
!define APP_SLAVE_EXE "KapamilyaSerena_Slave.exe"
!define UNINSTALL_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\KapamilyaSerena"
!define AT_KEY "SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena"

Name "${APP_NAME} v${APP_VERSION}"
OutFile "..\Kapamilya-Serena-Windows-Setup.exe"
InstallDir "$PROGRAMFILES64\Kapamilya Serena"
InstallDirRegKey HKLM "${UNINSTALL_KEY}" "InstallLocation"
RequestExecutionLevel admin
BrandingText "${APP_NAME} v${APP_VERSION} — Bayanihan • Magna Carta • Kapamilya"

; ----------------------------------------------------------------------------
; Modern UI 2 Configuration
; ----------------------------------------------------------------------------
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "${APP_NAME} v${APP_VERSION} セットアップへようこそ"
!define MUI_WELCOMEPAGE_TEXT "Maligayang pagdating sa ating tahanan!$\r$\n$\r$\nこのウィザードは、${APP_NAME} v${APP_VERSION}（Windows 深部階層ツリー解析・セキュアデスクトップ / UAC 完全対応・EmbeddingGemma 2 + Gemma 4 搭載ネイティブ AI スクリーンリーダー）を PC にインストールします。$\r$\n$\r$\nインストール中は Kapamilya 音楽（kapamilya_installer_music.wav）が BGM として流れます。"

!define MUI_FINISHPAGE_RUN "$INSTDIR\${APP_EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "${APP_NAME} を今すぐ起動する"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\documentation\README.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "README（ユーザーガイド・ショートカット一覧）を開く"

!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "..\documentation\README.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH

!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "Japanese"
!insertmacro MUI_LANGUAGE "English"

; ----------------------------------------------------------------------------
; Version Information
; ----------------------------------------------------------------------------
VIProductVersion "5.0.0.0"
VIAddVersionKey /LANG=${LANG_JAPANESE} "ProductName" "${APP_NAME}"
VIAddVersionKey /LANG=${LANG_JAPANESE} "CompanyName" "${APP_PUBLISHER}"
VIAddVersionKey /LANG=${LANG_JAPANESE} "LegalCopyright" "Copyright (c) 2026 SHINJI SAKIYAMA. All Rights Reserved."
VIAddVersionKey /LANG=${LANG_JAPANESE} "FileDescription" "${APP_NAME} Official NSIS Installer (with Kapamilya Music)"
VIAddVersionKey /LANG=${LANG_JAPANESE} "FileVersion" "${APP_VERSION}"
VIAddVersionKey /LANG=${LANG_JAPANESE} "ProductVersion" "${APP_VERSION}"

; ----------------------------------------------------------------------------
; Reserve Kapamilya Installer Music for immediate playback on launch
; ----------------------------------------------------------------------------
ReserveFile "..\waves\kapamilya_installer_music.wav"

Function .onInit
  ${If} ${RunningX64}
    SetRegView 64
  ${EndIf}
  InitPluginsDir
  File "/oname=$PLUGINSDIR\kapamilya_installer_music.wav" "..\waves\kapamilya_installer_music.wav"
  ; Play Kapamilya Music asynchronously in loop (SND_FILENAME | SND_ASYNC | SND_LOOP = 0x00020009)
  System::Call 'winmm.dll::PlaySoundW(w "$PLUGINSDIR\kapamilya_installer_music.wav", i 0, i 0x00020009)'
FunctionEnd

Function .onGUIEnd
  ; Stop Kapamilya Music cleanly when installer closes
  System::Call 'winmm.dll::PlaySoundW(i 0, i 0, i 0)'
FunctionEnd

; ----------------------------------------------------------------------------
; Main Installation Section
; ----------------------------------------------------------------------------
Section "Kapamilya Serena Core & Deep Windows Hierarchy Engine" SecMain
  SectionIn RO

  ; Terminate existing running instance if any
  nsExec::ExecToLog 'taskkill /F /IM "${APP_EXE}"'
  nsExec::ExecToLog 'taskkill /F /IM "${APP_UIACCESS_EXE}"'
  nsExec::ExecToLog 'taskkill /F /IM "${APP_SLAVE_EXE}"'

  ; 1. Root Core Executables & Metadata
  SetOutPath "$INSTDIR"
  File "..\${APP_EXE}"
  File "..\${APP_UIACCESS_EXE}"
  File "..\${APP_SLAVE_EXE}"
  File "..\LICENSE"
  File "..\README.md"
  File "..\version.txt"

  ; 2. Documentation Hierarchy (README.txt & HTML User Guide)
  SetOutPath "$INSTDIR\documentation"
  File "..\documentation\README.txt"
  File "..\documentation\userGuide.html"

  ; 3. Waves Hierarchy (Kapamilya Installer Music & Tagalog Greetings)
  SetOutPath "$INSTDIR\waves"
  File "..\waves\kapamilya_installer_music.wav"
  File "..\waves\tagalog_startup.wav"
  File "..\waves\tagalog_shutdown.wav"
  File "..\waves\tagalog_lock.wav"

  ; 4. Dictionary Hierarchy (JIS X 0208 Offline Kanji Dictionary)
  SetOutPath "$INSTDIR\dic"
  File "..\dic\kanji_dic.txt"

  ; Reset working directory to $INSTDIR for shortcuts
  SetOutPath "$INSTDIR"

  ; 5. Write Uninstaller
  WriteUninstaller "$INSTDIR\uninstall.exe"

  ; 6. Register Windows Ease of Access / Assistive Technology (Secure Desktop & Winlogon Support)
  WriteRegStr HKLM "${AT_KEY}" "ATExe" "${APP_UIACCESS_EXE}"
  WriteRegStr HKLM "${AT_KEY}" "ApplicationName" "${APP_NAME}"
  WriteRegStr HKLM "${AT_KEY}" "Description" "Kapamilya Serena Native Windows AI Screen Reader (Secure Desktop, UAC, Deep UIA/MSAA Hierarchy, EmbeddingGemma 2 + Gemma 4)"
  WriteRegStr HKLM "${AT_KEY}" "Profile" '<ApplicationProfile><AT name="KapamilyaSerena"/></ApplicationProfile>'
  WriteRegStr HKLM "${AT_KEY}" "SimpleProfile" "KapamilyaSerena"
  WriteRegStr HKLM "${AT_KEY}" "StartExe" "$INSTDIR\${APP_UIACCESS_EXE}"
  WriteRegStr HKLM "${AT_KEY}" "StartParams" ""
  WriteRegStr HKLM "${AT_KEY}" "TerminateOnDesktopSwitch" "0"
  WriteRegDWORD HKLM "${AT_KEY}" "CopySettingsToLockedDesktop" 1

  ; 7. Register Windows Add/Remove Programs (Uninstall Registry)
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayName" "${APP_NAME}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayVersion" "${APP_VERSION}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "Publisher" "${APP_PUBLISHER}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "URLInfoAbout" "${APP_URL}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "DisplayIcon" "$INSTDIR\${APP_EXE}"
  WriteRegStr HKLM "${UNINSTALL_KEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr HKLM "${UNINSTALL_KEY}" "QuietUninstallString" '"$INSTDIR\uninstall.exe" /S'
  WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoModify" 1
  WriteRegDWORD HKLM "${UNINSTALL_KEY}" "NoRepair" 1

  ; 8. Register Current User Startup Option
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "KapamilyaSerena" '"$INSTDIR\${APP_EXE}"'

  ; 9. Create Start Menu & Desktop Shortcuts (including README / User Guide)
  CreateDirectory "$SMPROGRAMS\Kapamilya Serena"
  CreateShortCut "$SMPROGRAMS\Kapamilya Serena\Kapamilya Serena.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
  CreateShortCut "$SMPROGRAMS\Kapamilya Serena\Kapamilya Serena (UI Access / Secure Desktop).lnk" "$INSTDIR\${APP_UIACCESS_EXE}" "" "$INSTDIR\${APP_UIACCESS_EXE}" 0
  CreateShortCut "$SMPROGRAMS\Kapamilya Serena\README (ユーザーガイド).lnk" "$INSTDIR\documentation\README.txt"
  CreateShortCut "$SMPROGRAMS\Kapamilya Serena\HTML ユーザーガイド.lnk" "$INSTDIR\documentation\userGuide.html"
  CreateShortCut "$SMPROGRAMS\Kapamilya Serena\Kapamilya Serena のアンインストール.lnk" "$INSTDIR\uninstall.exe"
  CreateShortCut "$DESKTOP\Kapamilya Serena.lnk" "$INSTDIR\${APP_EXE}" "" "$INSTDIR\${APP_EXE}" 0
SectionEnd

; ----------------------------------------------------------------------------
; Uninstaller Section
; ----------------------------------------------------------------------------
Section "Uninstall"
  ${If} ${RunningX64}
    SetRegView 64
  ${EndIf}

  nsExec::ExecToLog 'taskkill /F /IM "${APP_EXE}"'
  nsExec::ExecToLog 'taskkill /F /IM "${APP_UIACCESS_EXE}"'
  nsExec::ExecToLog 'taskkill /F /IM "${APP_SLAVE_EXE}"'

  Delete "$DESKTOP\Kapamilya Serena.lnk"
  Delete "$SMPROGRAMS\Kapamilya Serena\*.*"
  RMDir "$SMPROGRAMS\Kapamilya Serena"

  Delete "$INSTDIR\documentation\*.*"
  RMDir "$INSTDIR\documentation"
  Delete "$INSTDIR\waves\*.*"
  RMDir "$INSTDIR\waves"
  Delete "$INSTDIR\dic\*.*"
  RMDir "$INSTDIR\dic"

  Delete "$INSTDIR\${APP_EXE}"
  Delete "$INSTDIR\${APP_UIACCESS_EXE}"
  Delete "$INSTDIR\${APP_SLAVE_EXE}"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\README.md"
  Delete "$INSTDIR\version.txt"
  Delete "$INSTDIR\uninstall.exe"
  RMDir "$INSTDIR"

  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "KapamilyaSerena"
  DeleteRegKey HKLM "${AT_KEY}"
  DeleteRegKey HKLM "${UNINSTALL_KEY}"
SectionEnd
