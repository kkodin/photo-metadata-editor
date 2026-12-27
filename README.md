# 写真メタデータ編集ツール 引継ぎ書

最終更新：2026-12-27（KKDP）

## 1. 概要と場所
- 開発フォルダ：`C:\Users\OWNER\開発\メタデータ編集`
- 公開設定：非公開（業務ツール）
- 配布先（OneDrive）：`C:\Users\OWNER\OneDrive - 株式会社　ハシックス\デスクトップ\プログラム\メタデータ編集`

## 2. 主なファイル構成
- `outputs\JPEGメタデータ編集.html`：ブラウザ版／アプリ内蔵 UI 本体
- `outputs\写真メタデータ編集.exe`：Windows 1ファイル実行アプリ（WebView2 + C# ホスト）
- `outputs\photo-timestamp.ps1` / `start.cmd` / `editor-server.ps1` / `編集ツールを開く.cmd`：補助ツール一式
- `work\PhotoMetadataDesktop.cs`：EXE 用 Windows ホストのソース
- `work\desktop-adapter.js`：アプリ版用のファイル保存・日時変更・未保存確認アダプター
- `work\build-desktop.cjs`：EXE ビルドスクリプト
- `work\test-desktop.cjs` / `work\desktop-selftest.js`：EXE セルフテスト
- `work\test-measurement-fix.cjs` / `work\test-via-cdp.cjs`：写管屋互換（施工管理値 XMP）検証テスト

## 3. ビルドとテストの手順
開発フォルダ（`C:\Users\OWNER\開発\メタデータ編集`）で実行します。
- ビルド：`node .\work\build-desktop.cjs`
- アプリ実機テスト：`node .\work\test-desktop.cjs`
- 施工管理値 XMP 互換テスト：`node .\work\test-measurement-fix.cjs` のあと `node .\work\test-via-cdp.cjs`

## 4. 引継ぎ（2026-12-27）
### 終わったこと
- Codex 作業フォルダ（`C:\Users\OWNER\Documents\Codex\2026-12-27\new-chat`）から `C:\Users\OWNER\開発\メタデータ編集` へ開発環境を移行。
- 写管屋で施工管理値が表示されない不具合を修正（`measurement` / `item` 名前空間への正規化）。
- タブを最上部に配置し、左端に「写真取込」タブを追加。工事情報タブの二重スクロールを解消。
- 写真表示で黒枠全体より縮小されない下限設定、通常ホイールでの縦横スクロール廃止（`Ctrl＋ホイール` のみ拡大縮小）、`縮小`・`拡大`・`元に戻す` ボタン配置を実装。

### 途中のこと
- OneDrive 側の `JPEGメタデータ編集.html` は最新版へ更新済みだが、`写真メタデータ編集.exe` はアプリ起動中のため上書き未実施（アプリ終了後に上書きが必要）。
- Git の初期化・GitHub への登録（`アプリ一覧.txt` への追加）は未実施（利用者の許可後に実施する）。

### 次にやること
1. 利用者が開いている `写真メタデータ編集.exe` を閉じたあと、OneDrive 側へ最新の `outputs\写真メタデータ編集.exe` を上書きコピーする。
2. 必要であれば、利用者の許可を得て Git リポジトリ初期化および GitHub（`アプリ一覧.txt`）への登録を行う。
