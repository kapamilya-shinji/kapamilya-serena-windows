================================================================================
🇵🇭🤝🇯🇵 Kapamilya Serena for Windows v5.0.0 — 公式 README ＆ ユーザーガイド
Bayanihan • Magna Carta • Kapamilya
Powered by EmbeddingGemma 2 & Gemma 4 (Developed by Google DeepMind)
Copyright (C) 2026 Shinji Sakiyama (shinjisakiyama@gmail.com)
================================================================================

【1. はじめに（Overview）】
Kapamilya Serena for Windows は、全盲のシンガーソングライター・開発者である
Shinji Sakiyama（崎山真治）が、Bantay ng Dangal への魂の感謝（Utang na Loob）と
「Bayanihan • Magna Carta • Kapamilya」の3大理念のもと開発した、
Windows 11 / Windows 10 / Windows 8.1 完全対応のネイティブAIスクリーンリーダーです。

本ソフトウェアは、Nullsoft Scriptable Install System (NSIS v3.13) により Kapamilya 音楽とともに
Windows システムへ正式インストールされ、以下の階層構造を備えています：
  - KapamilyaSerena.exe          : メイン・スクリーンリーダー本体
  - KapamilyaSerena_uiAccess.exe : 管理者権限ウィンドウ・UIPI突破用 UIAccess 実行ファイル
  - KapamilyaSerena_Slave.exe    : セキュアデスクトップ（UAC / Winlogon / サインイン画面）ブリッジ
  - documentation\               : README.txt / userGuide.html（本ドキュメント・コマンド一覧）
  - waves\                       : Kapamilya インストーラー音楽・タガログ語音声挨拶・チャイム音源
  - dic\                         : JIS X 0208 漢字詳細読み辞書（kanji_dic.txt）
  - uninstall.exe                : NSIS 正式アンインストーラー

--------------------------------------------------------------------------------
【2. Kapamilya 修飾キー（無変換 ＋ Insert 標準対応 ／ CapsLock・変換も選択可能）＆ Kapamilya メニュー】
--------------------------------------------------------------------------------
■ Kapamilya 修飾キー（Kapamilya キー）
  - 初期設定では「無変換（Muhenkan）」と「Insert」の両方が Kapamilya 修飾キーとして有効です。
  - 無変換や Insert がないノートPC向けに、「CapsLock（英数）」や「変換（Henkan）」も
    メイン画面のチェックボックスまたは「Kapamilya + M」ダイアログでいつでも有効化できます。

■ Kapamilya キー ＋ 各キー（Kapamilya + K メニュー ＆ NVDA 互換操作 ＋ 独自機能）
  - Kapamilya + K       : 🌺 Kapamilya メニューを開く（Kapamilya の頭文字 K！全20項目の環境設定・独自AI機能・深部ツール・音楽・ヘルプ。※Kapamilya+N でも起動可）
  - Kapamilya + Q       : 🚪 終了・再起動ダイアログを開く
  - Kapamilya + S       : 🔊 読み上げモード切替（「しゃべる」→「ビープ音」→「オフ」）
  - Kapamilya + 1       : ❓ 入力ヘルプモード切替（キーを押すと機能と読み上げの説明をするモード）
  - Kapamilya + Space   : 🔀 ブラウズモード（閲覧） / フォーカスモード（文字入力）切替
  - Kapamilya + F7      : 📋 要素リストダイアログ（見出し / リンク / ボタン / フォーム一覧検索）
  - Kapamilya + T       : 現在のウィンドウタイトル＆ステータスバー読み上げ
  - Kapamilya + B       : アクティブウィンドウの全文読み上げ
  - Kapamilya + ↑ / L   : 現在行の読み上げ（Shift 併用で親オブジェクトへ移動）
  - Kapamilya + ↓ / A   : 現在位置から全文読み上げ（Shift 併用で子オブジェクトへ移動）
  - Kapamilya + C       : クリップボード内のテキストを読み上げ
  - Kapamilya + F12     : 現在時刻・日付・バッテリー・稼働状態の読み上げ
  - Kapamilya + Tab     : 現在のフォーカス要素の Windows 深部階層ツリー・UIA/MSAA 構造解剖読み上げ
  - Kapamilya + J       : 現在の文字・単語の JIS X 0208 9,307字「漢字詳細読み」
  - Kapamilya + M       : ⌨️ Kapamilya 修飾キー設定ダイアログ（無変換 / Insert / CapsLock / 変換）

■ 全世界 IME（日本語・中国語・韓国語・多言語インプットメソッド）＆ 単体矢印キー操作
  - スペースキー / 変換キー : IME 変換候補と一文字ずつの「漢字詳細読み」を即座に読み上げ
  - Enter キー（確定時）    : IME で確定した文字列をそのまま「確定：〇〇」と読み上げ
  - 上下矢印キー（↑ / ↓ 単体）: 行移動（現在行のテキストを1行まるごと読み上げ）
  - 左右矢印キー（← / → 単体）: 1文字読み（移動先の1文字を漢字詳細読み付きで読み上げ）
  - 半角/全角・かな・英数・Win+Space : 日本語（全角かな/カタカナ/半角英数）・中国語（簡体字ピンイン/繁体字注音）・韓国語（ハングル/韓字）・英語・タガログ語など全世界の IME 切替状態を自動アナウンス

■ Kapamilya Serena 独自機能ショートカット（NVDA・JAWS を超える独自体験）
  - Kapamilya + G       : 🧠 Kapamilya Kausap（Gemma 4 AI マルチリンガル対話・画面相談室）
  - Kapamilya + O       : 🔐 0秒 ワンタイムパスワード（OTP / 6〜8桁認証コード）自動抽出＆クリップボードコピー
  - Kapamilya + P       : 🛡️ AI アンチ・フィッシング＆詐欺画面・偽警告リアルタイム検閲シールド
  - Kapamilya + H       : 🗾 47都道府県ふるさと方言 ＆ フィリピン・タガログ語 カパミリャ温もり挨拶・時報
  - Kapamilya + W       : 📜 スピーチ履歴リングバッファ・ビューア（直近100件の読み上げ確認＆1キーでコピー）
  - Kapamilya + I       : 🖼️ 指/カーソル位置の要素＆切り抜き画像 Gemma 4 空間AI解説
  - Kapamilya + D       : 🦻 盲ろう（デフブラインド）ゆっくり明瞭モード（0.78倍速）切替

--------------------------------------------------------------------------------
【3. Windows 深部階層・セキュアデスクトップ・システムコンポーネント操作キー】
--------------------------------------------------------------------------------
■ Windows 深部階層オブジェクトナビゲーション（TreeWalker + MSAA + Gemma 4）
  - Ctrl + Shift + O / Kapamilya + Tab : 現在の要素の Windows 深部階層パス（ルートからの構造・深さ・子要素数・プロセス名）を解剖読み上げ
  - Alt + Shift + ↑ (または Kapamilya + Shift + ↑) : 親階層オブジェクトへ移動
  - Alt + Shift + ↓ (または Kapamilya + Shift + ↓) : 先頭の子階層オブジェクトへ移動
  - Alt + Shift + ← (または Kapamilya + Shift + ←) : 前の兄弟オブジェクトへ移動
  - Alt + Shift + → (または Kapamilya + Shift + →) : 次の兄弟オブジェクトへ移動
  - Alt + Shift + Enter (または Kapamilya + Shift + Enter) : 現在のナビオブジェクトを実行（Invoke / フォーカス移動）

■ Windows システムコンポーネント・セキュアデスクトップ直接読み上げ
  - Kapamilya + F1 / Ctrl + Shift + F1 : システムトレイ（通知領域・時計・Wi-Fi・音量・隠れたアイコン）一覧を直接読み上げ
  - Kapamilya + F2 / Ctrl + Shift + F2 : タスクバー実行中アプリケーション一覧を直接読み上げ
  - Kapamilya + F3 / Ctrl + Shift + F3 : Windows トースト通知・アクションセンターを直接読み上げ
  - Kapamilya + F4 / Ctrl + Shift + F4 : セキュアデスクトップ（UAC ユーザーアカウント制御・Winlogon）・管理者ウィンドウ深層読み上げ

■ テーブル（表・DataGrid）2次元セル移動
  - Ctrl + Alt + ↑ / ↓    : テーブルの上の行 / 下の行のセルへ移動
  - Ctrl + Alt + ← / →    : テーブルの左の列 / 右の列のセルへ移動

--------------------------------------------------------------------------------
【4. ブラウズモード時の22種シングルキー高速移動（Shift+キーで逆方向）】
--------------------------------------------------------------------------------
  H (見出し), 1〜6 (見出しレベル1〜6), L (リスト), I (リスト項目), T (テーブル・表),
  K (リンク), U (未訪問リンク), V (訪問済みリンク), F (フォーム要素), E (文字入力欄),
  B (ボタン), X (チェックボックス), C (コンボボックス), R (ラジオボタン),
  G (画像), Q (引用ブロック), D (ランドマーク領域), M (フレーム), S (区切り線),
  N (非リンク本文ブロック), O (埋め込みオブジェクト)

================================================================================
公式サイト: https://kapamilya.gitlab.io
公式リポジトリ: https://gitlab.com/kapamilya/kapamilya-serena-windows
================================================================================
