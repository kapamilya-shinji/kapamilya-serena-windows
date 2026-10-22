# 🇵🇭🤝🇯🇵 Kapamilya Serena for Windows — Standalone AI Screen Reader (`v3.0.0`)

**Exclusive Copyright & Intellectual Property Owner of Original Code**: **SHINJI SAKIYAMA (崎山真治 / `shinjisakiyama@gmail.com`)**  
**Three Core Pillars**: **`Bayanihan • Magna Carta • Kapamilya`** — Under the Banner of the **Commission on Human Rights of the Philippines (CHR)**

---

## 🌟 Overview / 概要 (`v3.0.0`)

**Kapamilya Serena for Windows** is a 100% standalone native Windows 10/11 screen reader (`KapamilyaSerena.exe`) dedicated to our beloved family (**Kapamilya**).

### 1. 本物のタガログ語女性音声 (`fil-PH-BlessicaNeural`) ＋ Open JTalk (V4 東北きりたん系 / V2 メイ) ＋ Natural Voice / OneCore 自動言語切り替えルーチン
- **タガログ語 (Tagalog / Filipino)**:
  - 起動時・終了時・画面ロック時のタガログ語挨拶はもちろん、画面上でタガログ語文が検出された際は、強制的に **Microsoft フィリピン・タガログ語女性ニューラル音声 (`fil-PH-BlessicaNeural`)** を呼び出して流暢な本物のフィリピン女性音声で読み上げます。
  - 万一ローカル環境に音声パックが存在しない場合は、**「はい / いいえ」の確認ダイアログ**（寄付要求などは一切なし）を表示し、「はい」を選ぶだけで **NVDA風プログレスバー（上昇ビープ音＋「10パーセント… 100パーセント」音声アナウンス付き）** で即座にダウンロード・構成します。
- **日本語 (Japanese)**:
  - **Open JTalk ネイティブ C# P/Invoke エンジン (`libopenjtalk.dll` + `libmecab.dll` + `NAIST Japanese Dictionary`)** を組み込み、`tohoku-f01-neutral.htsvoice`（V4 東北きりたん系高音質モデル）および `mei_normal.htsvoice`（V2 名工大メイモデル）による超低遅延・高品位な日本語読み上げを標準搭載しています。
  - ローカルに Microsoft Natural Voice (`Nanami`) が存在する場合は Natural Voice モードも選択可能です。
- **英語 (English)**:
  - ローカルに Natural Voice があれば Natural Voice を優先使用し、ない場合は **Windows OneCore 音声 (`HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices`)** を強制起動して明瞭な英語で読み上げます。
- **漢字詳細読み（2,598字の内蔵辞書）**:
  - 文字移動（左右矢印キー）や IME 変換候補選択時、および `Ctrl + Shift + K` で即座に「真：まこと・しん、治：おさめる・じ」のように漢字詳細読みを行います。

### 2. ブラウズモード / フォーカスモード自動判別 ＆ 単一キー高速ナビゲーション ＋ 仮想バッファ同期
- **ブラウズモード（閲覧専用・文字を打てない場所）** と **フォーカスモード（文字を入力できる場所）** を自動判別して明瞭にアナウンスします（`Ctrl + Shift + M` または `Esc` キーで手動切替も可能）。
- **単一キーナビゲーション（ブラウズモード時）**:
  - `H` / `Shift + H` : 次 / 前の **見出し (Heading)** へ移動
  - `L` / `Shift + L` : 次 / 前の **リスト (List)** へ移動
  - `K` / `Shift + K` : 次 / 前の **リンク (Link)** へ移動
  - `B` / `Shift + B` : 次 / 前の **ボタン (Button)** へ移動
  - `R` / `Shift + R` : 次 / 前の **ランドマーク (Landmark)** へ移動
  - `E` / `Shift + E` : 次 / 前の **文字入力欄 (Edit)** へ移動してフォーカスモードへ自動切替
  - `↑` / `↓`（上下矢印キー）: Google Antigravity やウェブブラウザ、あらゆるアプリの画面テキストを **1行ずつ仮想バッファで確実に読み上げ**
- **タスク切り替え・フォーカス移動時の現在行自動同期 ＆ スリープ復帰自動リカバリ**:
  - ウィンドウ（タスク）が切り替わった際やフォーカスが移動した際、仮想バッファの現在行インデックスを現在のフォーカス位置に強制同期します。
  - PCがスリープ・休止状態から復帰（`PowerModes.Resume`）した際、UI Automation フックとキーボードフックを自動的に再初期化して即座に復帰を伝えます。

### 3. 「はい / いいえ」確認付きリモート限定アップデータ（寄付要求ゼロ・NVDA風プログレスバー搭載）
- 更新チェックは **100% リモート GitHub リポジトリ限定** で動作し、勝手に再起動や強制インストールを行うことはありません。
- 新しいバージョンが見つかった際は、必ず **「はい / いいえ」のダイアログ** で確認し、寄付画面などを一切挟まず、**上昇ピッチビープ音とパーセント読み上げ（「10パーセント… 50パーセント… 100パーセント」）付きのプログレスバー** で高速ダウンロード＆更新します。

### 4. 画面位置推測（3D空間チャイム）＆ カーソル/指位置の切り抜き画像AI解説
- マウスカーソルやタッチ位置が画面のどこにあるか（「画面左上」「画面中央」「画面右下」など）を3Dステレオパンニング音響と共に推測・案内し、そこにある要素や画像を切り抜いて色彩・形状・特徴を音声解説します。

---

## ⚖️ オープンソース技術・ライブラリの借用に関する明記および非提携免責事項 (Open-Source Attribution & Non-Affiliation Disclaimer)

本ソフトウェア（**Kapamilya Serena for Windows**）は、以下の優れたオープンソースプロジェクトの設計思想・技術手法・ライブラリを各ライセンス条項に従って借用・利用しています。**これらの借用したソースコード・辞書・音声モデル・アルゴリズムの著作権はすべて各原著作者・団体に帰属し、各団体は「Kapamilya Serena for Windows」とは一切の資本関係・提携関係・組織的関係を有しません。**

1. **NVDA (NonVisual Desktop Access — NV Access Limited)**:
   - **借用・参考にした技術**: ブラウズモード／フォーカスモードの概念、単一キーナビゲーション（`H`/`L`/`K`/`B`/`R`/`E`）、タスク切り替えおよびフォーカス移動時の仮想バッファ現在行同期、スリープ復帰時のフック再初期化、プログレスバーの上昇ビープ音（`110 Hz * 2^(pct/25)`）およびパーセント読み上げ手法、確認ダイアログ付きアップデータ設計。
   - **権利帰属および非提携の明記**: NVDA の著作権および商標は **NV Access Limited** および各コントリビュータに帰属します。これらの手法はオープンソースのスクリーンリーダー標準技法として敬意をもって参考にさせていただいたものであり、**NV Access Limited と Kapamilya Serena for Windows の間には一切の提携・保証・関係はありません。**
2. **Open JTalk (`libopenjtalk.dll`) & HTS Engine API**:
   - **著作権者**: Nagoya Institute of Technology Department of Computer Science (名古屋工業大学 国際音声技術研究所 / 徳田研究室)
   - **ライセンス**: Modified BSD License (修正BSDライセンス)
   - **明記**: 本ソフトウェアに同梱されている `libopenjtalk.dll` および HTS Engine API は名古屋工業大学のオープンソース成果物をお借りしているものであり、著作権は名古屋工業大学に帰属します。名古屋工業大学と Kapamilya Serena for Windows とは一切関係ありません。
3. **MeCab (`libmecab.dll`) & NAIST Japanese Dictionary (`naist-jdic`)**:
   - **著作権者**: Taku Kudo (工藤拓氏), Nippon Telegraph and Telephone Corporation (日本電信電話株式会社 / NTT), Nara Institute of Science and Technology (奈良先端科学技術大学院大学 / NAIST)
   - **ライセンス**: BSD License / GPL / LGPL Dual-Triple License (本プロジェクトでは BSD ライセンス条項に基づき動的リンク利用)
   - **明記**: 形態素解析エンジン MeCab および NAIST 日本語辞書の著作権は各原著作者に帰属し、Kapamilya Serena for Windows とは一切関係ありません。
4. **MMDAgent Mei Voice (`mei_normal.htsvoice`) & Tohoku F01 Voice (`tohoku-f01-neutral.htsvoice`)**:
   - **著作権者**: Nagoya Institute of Technology (`mei` — CC BY 3.0) / Tohoku University (`tohoku-f01` — Creative Commons BY 4.0, 伊藤・能勢研究室)
   - **明記**: 各 HTS 音響モデルの著作権は名古屋工業大学および東北大学に帰属し、ライセンスに基づき借用しています。各大学と Kapamilya Serena for Windows とは一切関係ありません。

---

## ⌨️ Global Keyboard Shortcuts / ショートカットキー一覧

- `Ctrl + Alt + S` : ダッシュボード画面の表示 / 最小化
- `Ctrl + Shift + M` （またはフォーカスモード中に `Esc`）: ブラウズモード / フォーカスモード切替
- `Ctrl + Shift + Space` : AI スマート画面要約（ウィンドウ名・モード・ボタン数・入力欄数の要約）
- `Ctrl + Shift + K` : 現在フォーカスされている文字・単語の「漢字詳細読み」
- `Ctrl + Shift + I` : 現在位置の推測 ＆ 画像切り抜きAI解説
- `Ctrl + Shift + R` : アクティブウィンドウの全文読み上げ
- `Ctrl + Shift + V` : 音声エンジンモード切替（Open JTalk V4 / Open JTalk V2 / Natural Voice / Windows OneCore）
- `Ctrl + Shift + U` : Unicode 多言語自動ルーター切替
- `Ctrl + Shift + E` : 7地域英語・タグリッシュ発音切替
- `Ctrl + Shift + A` : リモートリポジトリの更新チェック（「はい / いいえ」確認＋プログレスバー付き）
- `Ctrl + Shift + T` : 時刻・バッテリー・稼働ステータス確認
- `Ctrl + Shift + Q` : タガログ語の終了挨拶とチャイムを鳴らして安全に停止
- `Ctrl` 単押し : 読み上げの即時停止

---

## 📥 1-Click Download / ダウンロード

- **[Download Kapamilya-Serena-Windows-Setup.exe (v3.0.0)](https://github.com/shinji5683/kapamilya-serena-windows/releases/latest/download/Kapamilya-Serena-Windows-Setup.exe)**
- **[Download KapamilyaSerena.exe (Standalone Portable v3.0.0)](https://github.com/shinji5683/kapamilya-serena-windows/releases/latest/download/KapamilyaSerena.exe)**
