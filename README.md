# 写真メタデータ編集ツール 引継ぎ書

最終更新：2026-12-27（KKDP）

## 1. 概要と場所
- 開発フォルダ：`C:\Users\OWNER\開発\メタデータ編集`
- GitHub リポジトリ：`https://github.com/kkodin/photo-metadata-editor.git`（ブランチ：`main`）
- 公開設定：公開（public／GitHub Pages 有効）
- 公開 URL：`https://kkodin.github.io/photo-metadata-editor/`
- 配布先（OneDrive）：`C:\Users\OWNER\OneDrive - 株式会社　ハシックス\デスクトップ\プログラム\メタデータ編集`

## 2. 主なファイル構成
- `index.html`：GitHub Pages 公開用 HTML（`outputs\JPEGメタデータ編集.html` と同一）
- `outputs\JPEGメタデータ編集.html`：ブラウザ版／アプリ内蔵 UI 本体
- `outputs\写真メタデータ編集.exe`：Windows 1ファイル実行アプリ（WebView2 + C# ホスト）
- `outputs\photo-timestamp.ps1` / `start.cmd` / `editor-server.ps1` / `編集ツールを開く.cmd`：補助ツール一式
- `work\PhotoMetadataDesktop.cs`：EXE 用 Windows ホストのソース（WinRT HEIC 変換対応含む）
- `work\desktop-adapter.js`：アプリ版用のファイル保存・日時変更・HEIC一括変換・未保存確認アダプター
- `work\build-desktop.cjs`：EXE ビルドスクリプト
- `work\test-desktop.cjs` / `work\desktop-selftest.js`：EXE セルフテスト
- `work\test-measurement-fix.cjs` / `work\test-via-cdp.cjs`：写管屋互換（施工管理値 XMP）検証テスト

## 3. ビルドとテストの手順
開発フォルダ（`C:\Users\OWNER\開発\メタデータ編集`）で実行します。
- ビルド：`node .\work\build-desktop.cjs`
- アプリ実機テスト：`node .\work\test-desktop.cjs`
- 施工管理値 XMP 互換テスト：`node .\work\test-measurement-fix.cjs` のあと `node .\work\test-via-cdp.cjs`
- 公開 HTML 更新時は `outputs\JPEGメタデータ編集.html` をルート `index.html` へコピーすること。

## 4. 引継ぎ（2026-12-27）
### 終わったこと
- Codex 作業フォルダ（`C:\Users\OWNER\Documents\Codex\2026-12-27\new-chat`）から `C:\Users\OWNER\開発\メタデータ編集` へ開発環境を移行し、GitHub 公開リポジトリ作成と `アプリ一覧.txt` への登録を完了。
- 写管屋で施工管理値が表示されない不具合を修正（`measurement` / `item` 名前空間への正規化・検証テスト PASS）。
- タブを最上部に配置し、左端に「写真取込」タブ、独立タブ「ファイル日時」「画素数・変換」を追加。SVG アイコンとページ切り替えアニメーション、二重スクロール解消を実装。
- 写真表示で黒枠全体より縮小されない下限設定、通常ホイールでの縦横スクロール廃止（`Ctrl＋ホイール` のみ拡大縮小）、`縮小`・`拡大`・`元に戻す` ボタンを実装。
- CALS サイズ対応の画素数変更（EXIF・XMP・ICC・RMETA 無変更）および WinRT による iOS 写真（HEIC / HEIF）→ JPEG 変換機能を実装。
- HTML 版から `写真メタデータ編集.exe` をダウンロードするボタンを追加し、GitHub Pages（`https://kkodin.github.io/photo-metadata-editor/`）での公開と OneDrive 側への反映を完了。

### 途中のこと・未検証のこと
- **未検証**：実機の `.heic` / `.heif` ファイルを用いた変換動作テスト（サンプル画像が手元になかったため、C# WinRT ビルドと起動まで確認済み。実ファイルでの動作確認が未実施）。
- **未検証**：実写管屋ソフトへの取り込みによる、施工管理値および CALS リサイズ後 JPEG の最終確認。
- 今回の区切り直前の状態はコミット済み（作業終了で GitHub へ送信すれば他 PC へ引き継げる状態）。

### 次にやること
1. 実機の iOS 写真（`.heic`）で「写真取込」からの変換および「画素数・変換」タブの一括変換を試し、必要に応じて EXIF 項目の引き継ぎや画質を調整する。
2. 写管屋で施工管理値・CALS リサイズ済み写真の取り込み結果を確認し、要望があれば調整する。
