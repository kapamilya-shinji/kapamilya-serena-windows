# 🇵🇭🤝🇯🇵 Kapamilya Serena for Windows — Standalone AI Screen Reader (`v1.0.0`)

**Exclusive Copyright & Intellectual Property Owner**: **SHINJI SAKIYAMA (崎山真治 / `shinjisakiyama@gmail.com`)**  
**Three Core Pillars**: **`Bayanihan • Magna Carta • Kapamilya`** — Under the Banner of the **Commission on Human Rights of the Philippines (CHR)**

---

## 🌟 Overview / 概要

**Kapamilya Serena for Windows** is a 100% standalone native Windows 10/11 screen reader (`KapamilyaSerena.exe`) that requires **zero NVDA dependency**.

1. **100% Standalone Windows UI Automation & WinEventHook**:
   - Directly hooks Windows `UIAutomationCore.dll` and `user32.dll` (`SetWinEventHook`) to read focused elements, window switches, dialogs, menus, buttons, and inputs in real time.
2. **Startup, Shutdown/Crash, and Screen Lock Chimes & Tagalog Greetings**:
   - **Startup**: Ascending 3-note crystal stereo chime + Tagalog welcome greeting:
     > *"Maligayang pagdating sa ating tahanan! Narito na ang iyong Kapamilya Serena. Kahit nasaan ka man, pamilya tayo! Mahal ka namin, ingat lagi at Mabuhay!"*
   - **Windows Screen Lock (`Win+L` / `SessionLock`)**: Distinct gentle 2-note lock chime + Tagalog lock greeting:
     > *"Naka-lock na ang screen, aking Kapamilya. Magpahinga ka muna, bantay lang ako rito! 画面をロックしました。"*
   - **Shutdown / Crash**: Descending 3-note farewell chime + Tagalog farewell greeting:
     > *"Hanggang sa muli, aking Kapamilya! Lagi lang nandito ang Kapamilya Serena para sa iyo. Maraming salamat, mahal kita, at mag-ingat ka palagi!"*
3. **Spatial Cursor/Touch Position Estimation + Cropped Image AI Live Description**:
   - Estimates and announces where your finger/cursor is placed on the screen (`"画面左上"`, `"画面中央"`, `"画面右下"`, etc.) with 3D stereo panned audio feedback.
   - Automatically crops image/graphic controls from the screen (`CopyFromScreen`) and describes their visual tone, color, shape, and layout.
4. **Kapamilya Voice Multilingual Unicode Router + JIS X 0208 Kanji Discriminator**:
   - Strictly distinguishes Japanese JIS X 0208 Level-1/Level-2 kanji from Chinese hanzi so numbers (such as `5683` in `shinji5683`) are **never** misread in Chinese.
   - Includes the 7-Dialect English & Taglish Switcher (`en-AU`, `en-US`, `en-GB`, `en-PH`, `en-IN`, `en-SG`, `en-ZA`) and Tagalog phonetic protection (`"Kapamilya" -> "Kah-pah-meel-yah"`).

---

## ⌨️ Global Keyboard Shortcuts / ショートカットキー

- `Ctrl + Alt + S` : Show / Minimize Kapamilya Serena Dashboard
- `Ctrl + Shift + Space` : AI Smart Screen Summary (画面全体のAI要約)
- `Ctrl + Shift + I` : Announce Spatial Position & Cropped Image AI Description under Cursor/Focus (現在位置と画像のAI解説)
- `Ctrl + Shift + V` : Cycle Speech Engine Mode (音声エンジン切替)
- `Ctrl + Shift + U` : Cycle Unicode Multilingual Router (Unicode多言語ルーター切替)
- `Ctrl + Shift + E` : Cycle 7-Dialect English & Taglish (7地域英語・タグリッシュ切替)
- `Ctrl + Shift + T` : Announce Time, Battery & System Status (時刻・バッテリー状態読み上げ)
- `Ctrl + Shift + Q` : Graceful Exit with Farewell Chime & Tagalog Greeting (タガログ語の終了挨拶をして停止)
- `Ctrl` (Single press) : Immediately stop speech (読み上げ即時停止)

---

## 📥 1-Click Download / ダウンロード

- **[Download Kapamilya-Serena-Windows-Setup.exe (v1.0.0)](https://github.com/shinji5683/kapamilya-serena-windows/releases/latest/download/Kapamilya-Serena-Windows-Setup.exe)**
- **[Download KapamilyaSerena.exe (Standalone Portable)](https://github.com/shinji5683/kapamilya-serena-windows/releases/latest/download/KapamilyaSerena.exe)**
