# 🇵🇭🤝🇯🇵 Kapamilya Serena (`v5.0.0` — Windows 11 / Windows 10 / Windows 8.1 Full Edition)

**Official Name**: **`Kapamilya Serena`** (for Windows 11, Windows 10 & Windows 8.1)  
**Exclusive Copyright & Intellectual Property Owner of Original Code**: **SHINJI SAKIYAMA (崎山真治 / `shinjisakiyama@gmail.com`)**  
**Three Core Pillars**: **`Bayanihan • Magna Carta • Kapamilya`** — Under the Banner of **Bantay ng Dangal**  
**AI Engines**: **`EmbeddingGemma 2`** + **`Gemma 4 (Developed by Google DeepMind)`**  
**Installer System**: **Nullsoft Scriptable Install System (NSIS v3.13 — `installer/kapamilya_serena_installer.nsi`)** with automatic **Kapamilya Installer Music (`waves/kapamilya_installer_music.wav`)**  
**License**: **GNU General Public License v2.0 (`LICENSE`)** — Incorporates official upstream **NVDA (`nvaccess/nvda`, NV Access Limited)** architecture under GPLv2.

---

## 🌟 Overview / 概要 (`v5.0.0` — Surpassing NVDA & Freedom Scientific JAWS)

**Kapamilya Serena** (`Kapamilya-Serena-Windows-Setup.exe` / `KapamilyaSerena.exe`) is a full-hierarchy native Windows 11 / Windows 10 / Windows 8.1 AI screen reader equipped with **EmbeddingGemma 2 + Gemma 4 (Developed by Google DeepMind)**, customizable **Kapamilya Modifier Keys (`無変換 Muhenkan` + `Insert` default, `CapsLock` / `変換 Henkan` selectable)**, the **🌺 Kapamilya Menu (`Kapamilya + N`)**, **Kapamilya Exclusive Features**, deep Windows UIA/MSAA/Win32 hierarchy inspection, and Secure Desktop (`Winlogon`) & UAC (`consent.exe`) support.

### 1. ⌨️ Kapamilya 修飾キー（標準：`無変換` ＋ `Insert` ／ `CapsLock`・`変換` も選択可能）＆ 🌺 Kapamilya メニュー (`Kapamilya + K`)
- **選べる Kapamilya 修飾キー (`Kapamilya + M` またはメイン画面のチェックボックス)**:
  - **初期設定**: 日本語キーボードで親指1つで押せる **「無変換 (`Muhenkan`)」** と、デスクトップ・テンキー標準の **「`Insert`」** の両方が最初から有効です。
  - **ノートPC配列対応**: `無変換` や `Insert` がないキーボードのために、**「`CapsLock`（英数）」** や **「`変換` (`Henkan`)」** もチェックボックスで自由に有効化・保存できます。
- **🌺 Kapamilya メニュー (`Kapamilya + K` / `無変換 + K` / `Insert + K` / `CapsLock + K` / トレイアイコン)**:
  - **Kapamilya** の頭文字 **`K`** でいつでも一発起動！（`Kapamilya + N` でも開けます）。上下矢印キーと `Enter` だけで全20項目（環境設定、Kapamilya独自AI機能、Windows深部構造ツール、Kapamilya音楽BGM、README/HTMLガイド、終了・再起動）に即座にアクセスできます。
- **全世界 IME（日本語・中国語・韓国語・多言語インプットメソッド `imm32.dll` + UIA）＆ 単体矢印キー完全対応**:
  - **スペースキー / 変換キー**: IME 変換候補と一文字ずつの「漢字詳細読み」を即座に読み上げます。
  - **Enter キー（確定時）**: IME で変換・確定した文字列をそのまま「確定：〇〇」と読み上げます。
  - **上下矢印キー（`↑` / `↓` 単体）**: 行移動（現在行のテキストを1行まるごと読み上げ）。
  - **左右矢印キー（`←` / `→` 単体）**: 1文字読み（移動先の1文字を JIS X 0208 漢字詳細読み付きで読み上げ）。
  - **全世界 IME モード切替通知**: 日本語（全角ひらがな・全角カタカナ・半角英数）、中国語（簡体字ピンイン・繁体字注音/倉頡）、韓国語（ハングル・韓字）、英語、フィリピン・タガログ語、スペイン語など全世界の IME 切替を自動アナウンスします。
- **`Kapamilya + キー` 操作体系**:
  - `Kapamilya + K` (または `N`) : 🌺 Kapamilya メニューを開く
  - `Kapamilya + Q` : 終了・再起動ダイアログを開く
  - `Kapamilya + S` : 読み上げモード切替（`しゃべる` → `ビープ音` → `オフ`）
  - `Kapamilya + 1` : 入力ヘルプモード切替（押したキーの名前と機能を音声で案内）
  - `Kapamilya + Space` : ブラウズモード（閲覧） / フォーカスモード（文字入力）切替
  - `Kapamilya + F7` : 要素リストダイアログ（見出し・リンク・ボタン・フォーム検索）
  - `Kapamilya + T` : ウィンドウタイトル＆ステータスバー読み上げ
  - `Kapamilya + B` : ウィンドウ全文読み上げ
  - `Kapamilya + Up` / `L` : 現在行読み上げ
  - `Kapamilya + Down` / `A` : 現在位置から全文読み上げ
  - `Kapamilya + C` : クリップボード読み上げ
  - `Kapamilya + F12` : 現在時刻・日付・バッテリー状態読み上げ
  - `Kapamilya + J` : フォーカス文字の漢字詳細読み

### 2. 🌟 Kapamilya Serena 独自機能（単なるクローンではない、NVDA・JAWS を超える独自体験）
1. **🔐 `Kapamilya + O` — 0秒 ワンタイムパスワード (OTP / 認証コード) 自動抽出＆コピー**:
   - 画面やメール、ブラウザ、クリップボードにある6桁〜8桁の認証コード（2FA / OTP）を0秒で自動抽出し、1文字ずつ明瞭に読み上げると同時にクリップボードへ自動コピーします（そのまま `Ctrl + V` で貼り付け可能）。
2. **🛡️ `Kapamilya + P` — AI アンチ・フィッシング＆詐欺画面・偽サポート警告検閲シールド**:
   - 現在開いている画面やメールに、口座凍結・緊急性を煽る詐欺文言・偽サポート警告・不審URLパターンがないかを `Gemma 4` がリアルタイム診断して音声で警告します。
3. **🗾 `Kapamilya + H` — 47都道府県ふるさと方言 ＆ フィリピン・タガログ語 カパミリャ温もり挨拶・時報**:
   - 日本全国47都道府県の温かいふるさと方言と、フィリピンの家族（Kapamilya）のタガログ語挨拶で現在時刻とエールを届けます。
4. **📜 `Kapamilya + W` — スピーチ履歴リングバッファ・ビューア（直近100件の読み上げ確認＆1キーコピー）**:
   - 聞き逃した通知やエラーメッセージ、URLなどを直近100件の履歴リストから上下矢印で選び、`Enter` 1つでクリップボードへコピーできます。
5. **🧠 `Kapamilya + G` — `Kapamilya Kausap`（Gemma 4 AI マルチリンガル対話・画面相談室）** ＆ **🚀 `Ctrl + Shift + N` — 5大次世代 AI スイート（自律UI操作エージェント / 3D空間オーディオソナー / 画面タイムマシン / 音波グラフ）**。
6. **🎵 Kapamilya 音楽 (`waves/kapamilya_installer_music.wav`)**:
   - NSIS インストーラー起動中に自動再生されるほか、インストール後も Kapamilya メニューからいつでも BGM として再生・停止できます。

### 3. 🌳 Windows 深部構造（UIA / MSAA / Win32 階層ツリー）＆ セキュアデスクトップ・UAC・全 Windows コンポーネント完全読解
- **`Kapamilya + Tab` / `Ctrl + Shift + O` — Windows 深部階層ツリー・インスペクター（Deep Hierarchy Inspector）**:
  - デスクトップ最上位 (`Desktop`) から現在の要素までの全祖先パス、子要素数、兄弟要素数、Win32 `HWND`、プロセス ID、クラス名、`AutomationId`、対応 ControlPattern を瞬時に解析し、`EmbeddingGemma 2` + `Gemma 4` で構造を音声解説します。
- **`Kapamilya + Shift + 矢印キー` / `Alt + Shift + 矢印キー` — オブジェクト階層ナビゲーション (`TreeWalker.ControlViewWalker`)**:
  - 上（親オブジェクト）、下（先頭の子オブジェクト）、左（前の兄弟）、右（次の兄弟）、`Enter`（実行）。
- **`Ctrl + Alt + 矢印キー` — 2次元テーブル行・列セルナビゲーション (`GridPattern` / `GridItemPattern`)**。
- **`Kapamilya + F1 / F2 / F3 / F4`（または `Ctrl + Shift + F1〜F4`）— Windows システムコンポーネント直読**:
  - `F1`: システムトレイ（通知領域 `Shell_TrayWnd` ＋ オーバーフロー領域）全アイコン直読
  - `F2`: タスクバーの実行中アプリケーション一覧直読
  - `F3`: Windows トースト通知・アクションセンター直読
  - `F4`: セキュアデスクトップ (`Winlogon`)・UAC 昇格ダイアログ (`consent.exe`)・管理者権限ウィンドウ深部診断

### 4. 純正 NSIS (Nullsoft Scriptable Install System v3.13) インストーラー ＆ 本格ソフトウェア階層構造
- **インストールディレクトリ階層 (`C:\Program Files\Kapamilya Serena\`)**:
  - `KapamilyaSerena.exe` / `KapamilyaSerena_uiAccess.exe` / `KapamilyaSerena_Slave.exe`
  - `documentation\README.txt` ＆ `documentation\userGuide.html`
  - `waves\kapamilya_installer_music.wav` / `tagalog_startup.wav` / `tagalog_shutdown.wav` / `tagalog_lock.wav`
  - `dic\kanji_dic.txt`（JIS X 0208 9,307字オフライン漢字詳細読み辞書）
  - `uninstall.exe`（NSIS 公式アンインストーラー）

---

## 📥 1-Click Download / ダウンロード (GitLab Official Releases)

- **[Download Kapamilya-Serena-Windows-Setup.exe (v5.0.0 Official NSIS Installer with Kapamilya Music)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/Kapamilya-Serena-Windows-Setup.exe)**
- **[Download KapamilyaSerena.exe (Standalone Executable v5.0.0)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/KapamilyaSerena.exe)**

## About the name "Kapamilya"

"Kapamilya" here is the personal brand of Shinji Sakiyama, named for his family (kapamilya = family). This project is not affiliated with ABS-CBN Corporation or any of its services. All Kapamilya-branded software in this repository is authored by Shinji Sakiyama.
