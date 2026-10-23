# 🇵🇭🤝🇯🇵 Kapamilya Serena (`v4.0.0` — Windows 11 / Windows 10 / Windows 8.1 Full Edition)

**Official Name**: **`Kapamilya Serena`** (for Windows 11, Windows 10 & Windows 8.1)  
**Exclusive Copyright & Intellectual Property Owner of Original Code**: **SHINJI SAKIYAMA (崎山真治 / `shinjisakiyama@gmail.com`)**  
**Three Core Pillars**: **`Bayanihan • Magna Carta • Kapamilya`** — Under the Banner of the **Commission on Human Rights of the Philippines (CHR)**  
**AI Engine**: **`Gemma 4 (Developed by Google DeepMind)`**  
**License**: **GNU General Public License v2.0 (`LICENSE`)** — Incorporates official upstream **NVDA (`nvaccess/nvda`, NV Access Limited)** architecture under GPLv2, while containing **ZERO (0.0mm / 0%) code from NVDA JP (`nvdajp` / Takuya Nishimoto)**.

---

## 🌟 Overview / 概要 (`v4.0.0` — Surpassing NVDA & Freedom Scientific JAWS)

**Kapamilya Serena** (`KapamilyaSerena.exe`) is a 100% standalone native Windows 11 / Windows 10 / Windows 8.1 AI screen reader equipped with **Gemma 4 (Developed by Google DeepMind)** and the complete navigation capabilities of official upstream NVDA.

### 1. `Gemma 4 (Developed by Google DeepMind)` フル装備（NVDA・JAWS を凌駕する次世代AI頭脳）
- **`Ctrl + Shift + G` — `Kapamilya Kausap`（Gemma 4 対話＆画面質問ダイアログ）**:
  - 現在の画面・ウィンドウ・選択テキスト・エラー内容について、`Gemma 4 (Developed by Google DeepMind)` に日本語・英語・タガログ語・スペイン語で直接質問・要約・翻訳・返信作成を依頼でき、即座に音声で回答します。
  - ローカルのオンデバイス Gemma 4（Ollama `gemma4:e4b` / `gemma4:e2b`）およびクラウド API、さらに通信ゼロで即応するローカル推論の3段階ハイブリッド構成を搭載。
- **AI 自己修復アクセシビリティ（ラベルなしボタン自動推論）**:
  - 従来のスクリーンリーダーで「ボタン（ラベルなし）」としか読まれなかった要素を、`AutomationId`・`HelpText`・クラス名・周辺構造から `Gemma 4 (Developed by Google DeepMind)` 推論エンジンがリアルタイムに自動補完します。
- **`Ctrl + Shift + Space` — Gemma 4 スマート画面要約** ＆ **`Ctrl + Shift + I` — Gemma 4 マルチモーダル画像・位置AI解説**。

### 2. Windows 11 / Windows 10 / Windows 8.1 完全対応 ＆ 本家 NVDA (`nvaccess/nvda`) 全22単一キーナビゲーション・要素リスト搭載
- **Windows 11 / Windows 10 / Windows 8.1 フルサポート**:
  - Per-Monitor DPI Awareness 対応、UI Automation + MSAA (`oleacc.dll`) + Win32 `WM_GETTEXT` ハイブリッド取得、および動的 Web/チャット通知を読む `EVENT_OBJECT_LIVEREGIONCHANGED` に完全対応。
- **本家 NVDA 互換・全22種類のブラウズモード単一キー高速ナビゲーション**:
  - `H` / `Shift + H` : 見出し (Heading)
  - `1`〜`6` / `Shift + 1`〜`6` : 見出しレベル 1〜6
  - `L` / `Shift + L` : リスト (List)
  - `I` / `Shift + I` : リスト項目 (List Item)
  - `T` / `Shift + T` : テーブル・表 (Table)
  - `K` / `Shift + K` : リンク (Link)
  - `U` / `Shift + U` : 未訪問リンク (Unvisited Link)
  - `V` / `Shift + V` : 訪問済みリンク (Visited Link)
  - `F` / `Shift + F` : フォーム要素 (Form Field)
  - `E` / `Shift + E` : 文字入力欄 (Edit Field — フォーカスモードへ自動切替)
  - `B` / `Shift + B` : ボタン (Button)
  - `X` / `Shift + X` : チェックボックス (Check Box)
  - `C` / `Shift + C` : コンボボックス (Combo Box)
  - `R` / `Shift + R` : ラジオボタン (Radio Button)
  - `G` / `Shift + G` : 画像・グラフィック (Graphic)
  - `Q` / `Shift + Q` : 引用ブロック (Blockquote)
  - `D` / `Shift + D` : ランドマーク領域 (Landmark)
  - `M` / `Shift + M` : フレーム・ドキュメント (Frame)
  - `S` / `Shift + S` : 区切り線 (Separator)
  - `N` / `Shift + N` : リンク以外の本文ブロック (Non-linked Text)
  - `O` / `Shift + O` : 埋め込みオブジェクト (Embedded Object)
- **`F7`（または `Ctrl + Shift + F7`）— 要素リストダイアログ（Elements List — 本家 `NVDA+F7` ＆ JAWS 互換）**:
  - 画面内の見出し・リンク・ボタン・フォーム要素・テーブル・ランドマークを一括一覧表示し、インクリメンタル検索フィルタで絞り込んで `Enter` で即実行またはフォーカス移動できます。
- **`Ctrl + Shift + C` — クリップボード読み上げ** ＆ **`Ctrl + Shift + W` — ウィンドウタイトル＆ステータスバー読み上げ**。

### 3. NVDA JP（西本卓也氏）のソースコード完全不使用（0.0mm）＆ 純正 Open JTalk + 9,307字漢字詳細辞書 + 本物のタガログ語女性音声 (`fil-PH-BlessicaNeural`)
- **NVDA JP (`nvdajp`) ソースコード 0.0mm（完全不使用）**:
  - 西本卓也氏による NVDA 日本語版のコードは 1ミリたりとも使用せず、名古屋工業大学の純正 Open JTalk (`libopenjtalk.dll`)・MeCab (`libmecab.dll`)・JIS X 0208 漢字識別器・内蔵 9,307字詳細読み辞書を C# P/Invoke で直接駆動しています。
- **🦻 盲ろう（デフブラインド）ゆっくり明瞭モード（`Ctrl + Shift + D`）** ＆ **通常速度モード（NVDA 50% 標準速度同期）**。

---

## ⚖️ ライセンスおよびオープンソース帰属表示 (`LICENSE`)

1. **Original Code & Architecture Copyright**:
   - Copyright © 2026 **SHINJI SAKIYAMA (`shinjisakiyama@gmail.com`)**.
2. **Official Upstream NVDA (`nvaccess/nvda` — NV Access Limited)**:
   - 本家 NV Access Limited の NVDA（GNU GPL v2）のブラウズモード単一キーナビゲーション体系、要素リスト設計、ハイブリッド UIA/MSAA オブジェクト解決、プログレスバー音響式（`110 Hz * 2^(pct/25)`）を GPLv2 ライセンスに基づき借用・統合しています（NVDA JP のコードは一切含みません）。
3. **Gemma 4 (Developed by Google DeepMind)**:
   - AI 要約・視覚解説・対話質問（Kapamilya Kausap）・自己修復ラベル推論に **Gemma 4 (Developed by Google DeepMind)** を搭載しています。
4. **Open JTalk & MeCab**:
   - Nagoya Institute of Technology (Modified BSD License) / Taku Kudo, NTT, NAIST (BSD License).

---

## 📥 1-Click Download / ダウンロード (GitLab Official Releases)

- **[Download Kapamilya-Serena-Windows-Setup.exe (v4.0.0)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/Kapamilya-Serena-Windows-Setup.exe)**
- **[Download KapamilyaSerena.exe (Standalone Portable v4.0.0)](https://gitlab.com/kapamilya/kapamilya-serena-windows/-/raw/main/dist/KapamilyaSerena.exe)**
