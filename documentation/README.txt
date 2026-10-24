================================================================================
🇵🇭🤝🇯🇵 Kapamilya Serena for Windows v5.0.0 — 公式 README ＆ ユーザーガイド
Bayanihan • Magna Carta • Kapamilya
Powered by EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind)
Copyright (C) 2026 Shinji Sakiyama (shinjisakiyama@gmail.com)
================================================================================

【1. はじめに（Overview）】
Kapamilya Serena for Windows は、全盲のシンガーソングライター・開発者である
Shinji Sakiyama（崎山真治）が、フィリピン人権委員会（CHR）への魂の感謝（Utang na Loob）と
「Bayanihan • Magna Carta • Kapamilya」の3大理念のもと開発した、
Windows 11 / Windows 10 / Windows 8.1 完全対応のスタンドアロンAIスクリーンリーダーです。

本ソフトウェアは、Nullsoft Scriptable Install System (NSIS) により Kapamilya 音楽とともに
Windows システムへ正式インストールされ、以下の階層構造を備えています：
  - KapamilyaSerena.exe          : メイン・スクリーンリーダー本体
  - KapamilyaSerena_uiAccess.exe : 管理者権限ウィンドウ・UIPI突破用 UIAccess 実行ファイル
  - KapamilyaSerena_Slave.exe    : セキュアデスクトップ（UAC / Winlogon / サインイン画面）ブリッジ
  - documentation\               : README.txt / userGuide.html（本ドキュメント・コマンド一覧）
  - waves\                       : Kapamilya インストーラー音楽・タガログ語音声挨拶・チャイム音源
  - dic\                         : JIS X 0208 漢字詳細読み辞書（kanji_dic.txt）
  - uninstall.exe                : NSIS 正式アンインストーラー

--------------------------------------------------------------------------------
【2. Windows 深部階層・セキュアデスクトップ・システムコンポーネント操作キー】
--------------------------------------------------------------------------------
■ Windows 深部階層オブジェクトナビゲーション（TreeWalker + MSAA + Gemma 4）
  - Ctrl + Shift + O      : 現在の要素の Windows 深部階層パス（ルートからの構造・深さ・子要素数・プロセス名）を解剖読み上げ
  - Alt + Shift + ↑ (上)  : 親階層オブジェクトへ移動
  - Alt + Shift + ↓ (下)  : 先頭の子階層オブジェクトへ移動
  - Alt + Shift + ← (左)  : 前の兄弟オブジェクトへ移動
  - Alt + Shift + → (右)  : 次の兄弟オブジェクトへ移動
  - Alt + Shift + Enter   : 現在のナビオブジェクトを実行（Invoke / フォーカス移動）

■ Windows システムコンポーネント・セキュアデスクトップ直接読み上げ
  - Ctrl + Shift + F1     : システムトレイ（通知領域・時計・Wi-Fi・音量・隠れたアイコン）一覧を直接読み上げ
  - Ctrl + Shift + F2     : タスクバー実行中アプリケーション一覧を直接読み上げ
  - Ctrl + Shift + F3     : Windows トースト通知・アクションセンターを直接読み上げ
  - Ctrl + Shift + F4     : セキュアデスクトップ（UAC ユーザーアカウント制御・Winlogon）・管理者ウィンドウ深層読み上げ

■ テーブル（表・DataGrid）2次元セル移動
  - Ctrl + Alt + ↑ / ↓    : テーブルの上の行 / 下の行のセルへ移動
  - Ctrl + Alt + ← / →    : テーブルの左の列 / 右の列のセルへ移動

--------------------------------------------------------------------------------
【3. Google DeepMind「EmbeddingGemma 2 ＋ Gemma 4」AI ショートカット一覧】
--------------------------------------------------------------------------------
  - Ctrl + Shift + N      : 次世代 5大AIスイート起動
                            1. 自律型AI操作エージェント（※決済・送金・削除は自動クリック停止の安全確認ロック付き）
                            2. 詐欺・ダークパターン・定期課金トラップAI検閲官
                            3. 画面変化のタイムマシン＆差分実況（「さっきと何が変わった？」）
                            4. グラフ音波変換（Audio Graph Sonification）＆ 公式「音声認証ボタン」0秒発見誘導
                            5. 個人専用「全アプリ手順書」自動記憶＆先回りナビ
  - Ctrl + Shift + G      : Kapamilya Kausap（Gemma 4 AI 対話＆画面質問ウィンドウ）
  - Ctrl + Shift + Space  : AI スマート画面要約
  - Ctrl + Shift + I      : マウス/フォーカス位置の要素＆切り抜き画像 AI 視覚解説

--------------------------------------------------------------------------------
【4. 基本ショートカット＆本家 NVDA 互換 22種ブラウズモード単キー移動】
--------------------------------------------------------------------------------
  - Ctrl + Alt + S        : Kapamilya Serena の起動 / ウィンドウ表示・最小化切替
  - Control キー単独      : 音声読み上げを即座に停止
  - Ctrl + Shift + M      : ブラウズモード（閲覧） / フォーカスモード（文字入力）切替
  - F7 / Ctrl + Shift + F7: 要素リストダイアログ（見出し / リンク / ボタン / フォーム一覧＆絞り込み検索）
  - Ctrl + Shift + K      : 現在フォーカスしている文字の「漢字詳細読み」
  - Ctrl + Shift + R      : アクティブウィンドウの全文読み上げ
  - Ctrl + Shift + C      : クリップボード内のテキストを読み上げ
  - Ctrl + Shift + W      : ウィンドウタイトル＆ステータスバー読み上げ
  - Ctrl + Shift + V      : 音声エンジンモード切替（Open JTalk V4 / V2 / Natural Voice / Windows OneCore）
  - Ctrl + Shift + U      : Unicode 多言語自動ルーター切替
  - Ctrl + Shift + E      : 7地域英語・タグリッシュ発音切替
  - Ctrl + Shift + D      : 盲ろう（デフブラインド）ゆっくり明瞭モード（0.78倍速）切替
  - Ctrl + Shift + T      : 現在時刻・OS・バッテリー・稼働状態の読み上げ
  - Ctrl + Shift + A      : 公式 GitLab リポジトリからの自動アップデート確認
  - Ctrl + Shift + Q      : タガログ語の終了挨拶をして Kapamilya Serena を終了

■ ブラウズモード時の22種シングルキー高速移動（Shift+キーで逆方向）
  H (見出し), 1〜6 (見出しレベル1〜6), L (リスト), I (リスト項目), T (テーブル・表),
  K (リンク), U (未訪問リンク), V (訪問済みリンク), F (フォーム要素), E (文字入力欄),
  B (ボタン), X (チェックボックス), C (コンボボックス), R (ラジオボタン),
  G (画像), Q (引用ブロック), D (ランドマーク領域), M (フレーム), S (区切り線),
  N (非リンク本文ブロック), O (埋め込みオブジェクト)

================================================================================
公式サイト: https://kapamilya.gitlab.io
公式リポジトリ: https://gitlab.com/kapamilya/kapamilya-serena-windows
================================================================================
