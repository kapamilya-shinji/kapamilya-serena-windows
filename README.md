# 🇵🇭🤝🇯🇵 Kapamilya Serena (`v5.0.0` — Windows 11 / Windows 10 / Windows 8.1 Full Edition)

**Official Name**: **`Kapamilya Serena`** (for Windows 11, Windows 10 & Windows 8.1)  
**Exclusive Copyright & Intellectual Property Owner of Original Code**: **SHINJI SAKIYAMA (崎山真治 / `shinjisakiyama@gmail.com`)**  
**Three Core Pillars**: **`Bayanihan • Magna Carta • Kapamilya`** — Under the Banner of the **Commission on Human Rights of the Philippines (CHR)**  
**AI Engines**: **`EmbeddingGemma 2`** + **`Gemma 4 (Developed by Google DeepMind)`**  
**Installer System**: **Nullsoft Scriptable Install System (NSIS v3.13 — `installer/kapamilya_serena_installer.nsi`)** with automatic **Kapamilya Installer Music (`waves/kapamilya_installer_music.wav`)**  
**License**: **GNU General Public License v2.0 (`LICENSE`)** — Incorporates official upstream **NVDA (`nvaccess/nvda`, NV Access Limited)** architecture under GPLv2.

---

## 🌟 Overview / 概要 (`v5.0.0` — Surpassing NVDA & Freedom Scientific JAWS)

**Kapamilya Serena** (`Kapamilya-Serena-Windows-Setup.exe` / `KapamilyaSerena.exe`) is a full-hierarchy native Windows 11 / Windows 10 / Windows 8.1 AI screen reader equipped with **EmbeddingGemma 2 + Gemma 4 (Developed by Google DeepMind)**, deep Windows UIA/MSAA/Win32 hierarchy inspection, Secure Desktop (`Winlogon`) & UAC (`consent.exe`) support, and a genuine **NSIS (Nullsoft Scriptable Install System)** installer that plays **Kapamilya Music** during installation.

### 1. 純正 NSIS (Nullsoft Scriptable Install System) インストーラー ＆ 本格ソフトウェア階層構造
- **NSIS v3.13 (`makensis.exe`) による公式インストーラー (`Kapamilya-Serena-Windows-Setup.exe`)**:
  - インストーラー起動と同時に **Kapamilya 音楽 (`waves/kapamilya_installer_music.wav`)** が自動再生され、インストール完了まで温かくガイドします。
  - Windows アクセシビリティ (`HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Accessibility\ATs\KapamilyaSerena`, `CopySettingsToLockedDesktop = 1`) に正式登録し、サインイン画面や UAC 昇格画面（セキュアデスクトップ）でもシームレスに稼働します。
- **インストールディレクトリ階層 (`C:\Program Files\Kapamilya Serena\`)**:
  - `KapamilyaSerena.exe` — メインスクリーンリーダー本体
  - `KapamilyaSerena_uiAccess.exe` — UIAccess / セキュアデスクトップ・管理者昇格ウィンドウ対応バイナリ
  - `KapamilyaSerena_Slave.exe` — デスクトップ切替 (`EVENT_SYSTEM_DESKTOPSWITCH`) 監視ワーカー
  - `documentation\README.txt` ＆ `documentation\userGuide.html` — 日本語・英語対応の完全ユーザーガイド（スタートメニューからも直接開けます）
  - `waves\kapamilya_installer_music.wav` / `tagalog_startup.wav` / `tagalog_shutdown.wav` / `tagalog_lock.wav` — Kapamilya インストーラー音楽＆タガログ語音声
  - `dic\kanji_dic.txt` — JIS X 0208 9,307字オフライン漢字詳細読み辞書
  - `uninstall.exe` — NSIS 公式アンインストーラー

### 2. Windows 深部構造（UIA / MSAA / Win32 階層ツリー）＆ セキュアデスクトップ・UAC・全 Windows コンポーネント完全読解
- **`Ctrl + Shift + O` — Windows 深部階層ツリー・インスペクター（Deep Hierarchy Inspector）**:
  - デスクトップ最上位 (`Desktop`) から現在の要素までの全祖先パス、子要素数、兄弟要素数、Win32 `HWND`、プロセス ID、クラス名、`AutomationId`、対応 ControlPattern を瞬時に解析し、`EmbeddingGemma 2` + `Gemma 4` で構造を音声解説します。
- **`Alt + Shift + 矢印キー` — NVDA 式オブジェクト階層ナビゲーション (`TreeWalker.ControlViewWalker`)**:
  - `Alt + Shift + Up` : 親オブジェクトへ移動
  - `Alt + Shift + Down` : 最初の子オブジェクトへ移動
  - `Alt + Shift + Left` : 前の兄弟オブジェクトへ移動
  - `Alt + Shift + Right` : 次の兄弟オブジェクトへ移動
  - `Alt + Shift + Enter` : 現在のナビゲーターオブジェクトを実行 (`Invoke` / クリック)
- **`Ctrl + Alt + 矢印キー` — 2次元テーブル行・列セルナビゲーション (`GridPattern` / `GridItemPattern`)**:
  - Excel、設定テーブル、Web 表などの行・列座標とヘッダーを正確に保ったまま上下左右のセルへ直接移動します。
- **`Ctrl + Shift + F1 / F2 / F3 / F4` — Windows システムコンポーネント直接読み上げ**:
  - `Ctrl + Shift + F1` : システムトレイ（通知領域 `Shell_TrayWnd` ＋ オーバーフロー領域）の全アイコン一覧読み上げ
  - `Ctrl + Shift + F2` : タスクバーの実行中アプリケーション一覧読み上げ
  - `Ctrl + Shift + F3` : Windows トースト通知・アクションセンター (`CoreWindow` / `XamlExplorerHostIsland`) の直接読み上げ
  - `Ctrl + Shift + F4` : セキュアデスクトップ (`Winlogon`)・UAC 昇格ダイアログ (`consent.exe`)・管理者権限ウィンドウ深部診断読み上げ

### 3. `EmbeddingGemma 2` + `Gemma 4 (Developed by Google DeepMind)` 次世代 AI スイート
- **`Ctrl + Shift + A` — 次世代 AI スイート (`ShowNextGenAiHorizonSuiteDialog`)**:
  1. 自律 AI エージェント (`Gemma 4 Autonomous UI Agent`) — 自然言語の指示から画面内の対象要素を `EmbeddingGemma 2` で特定し自動実行
  2. 空間オーディオ 3D レーダーソナー (`Spatial Audio 3D Radar`) — 画面上の要素の X/Y 座標を周波数と音像に変換して空間マッピング
  3. リアルタイム画面監視 (`Live Screen Diff Watcher`) — チャット着信・ビルド進行・エラー出現をミリ秒単位で検知
  4. 数式・コード・テーブル構造解析 (`Math / Code / Table Inspector`) — 複雑な表やインデント階層を論理構造へ変換
- **`Ctrl + Shift + G` (`Kapamilya Kausap`)** / **`Ctrl + Shift + Space` (Gemma 4 画面要約)** / **`Ctrl + Shift + I` (Gemma 4 視覚・位置 AI 解説)**。

### 4. 本家 NVDA (`nvaccess/nvda`) 全22単一キーナビゲーション ＆ `F7` 要素リスト搭載
- `H` (見出し), `1`〜`6` (見出しレベル), `L` (リスト), `I` (リスト項目), `T` (テーブル), `K` (リンク), `U` (未訪問リンク), `V` (訪問済みリンク), `F` (フォーム), `E` (入力欄), `B` (ボタン), `X` (チェックボックス), `C` (コンボボックス), `R` (ラジオボタン), `G` (画像), `Q` (引用), `D` (ランドマーク), `M` (フレーム), `S` (区切り線), `N` (非リンク本文), `O` (埋め込みオブジェクト)。
- **`F7`（または `Ctrl + Shift + F7`）**: 要素リストダイアログ（Elements List — インクリメンタル検索フィルタ付き）。

---

## 📥 1-Click Download / ダウンロード (GitLab Official Releases)

- **[Download Kapamilya-Serena-Windows-Setup.exe (v5.0.0 Official NSIS Installer with Kapamilya Music)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/Kapamilya-Serena-Windows-Setup.exe)**
- **[Download KapamilyaSerena.exe (Standalone Executable v5.0.0)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/KapamilyaSerena.exe)**
