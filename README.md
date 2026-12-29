# 写真メタデータ編集ツール 引継ぎ書

最終更新：2026-12-30（OWNERDT）

## 1. 概要と場所
- 開発フォルダ：`%USERPROFILE%\開発\メタデータ編集`（会社PC：`C:\Users\OWNER\開発\メタデータ編集` ／ 自宅PC：`C:\Users\mande\開発\メタデータ編集`）
- GitHub リポジトリ：`https://github.com/kkodin/photo-metadata-editor.git`（ブランチ：`main`）
- 公開設定：公開（public／GitHub Pages 有効）
- 公開 URL：`https://kkodin.github.io/photo-metadata-editor/`
- 配布先（OneDrive）：`C:\Users\OWNER\OneDrive - 株式会社　ハシックス\デスクトップ\プログラム\メタデータ編集`

## 2. 主なファイル構成
- `index.html`：GitHub Pages 公開用 HTML（`outputs\JPEGメタデータ編集.html` と同一）
- `outputs\JPEGメタデータ編集.html`：ブラウザ版／アプリ内蔵 UI 本体（ISOBMFF 生 EXIF 抽出・内蔵 `libheif` 変換対応）
- `outputs\写真メタデータ編集.exe`：Windows 1ファイル実行アプリ（WebView2 + C# ホスト + `libheif-js` 1.23.7 内蔵）
- `vendor\libheif\libheif-bundle.js` / `LICENSE.txt` / `NOTICE.txt`：HEIC/HEIF デコーダー（`libheif-js` 1.23.7・LGPL-3.0）
- `outputs\photo-timestamp.ps1` / `start.cmd` / `editor-server.ps1` / `編集ツールを開く.cmd`：補助ツール一式
- `work\PhotoMetadataDesktop.cs`：EXE 用 Windows ホストのソース（WinRT 変換＋生 EXIF 移植＋未導入PC向け内蔵デコーダー連携）
- `work\desktop-adapter.js`：アプリ版用のファイル保存・日時変更・HEIC変換フォールバック・進捗付き一括変換・未保存確認アダプター
- `work\app-icon.ico`：専用アプリアイコン（256/64/48/32/24/16px マルチサイズ・透過 PNG＋32bit DIB）
- `work\build-desktop.cjs` / `work\build-desktop.py`：EXE ビルドスクリプト（Node.js 版／Python 版。`/win32icon` 埋め込み・`index.html` 同期も実施）
- `work\test-desktop.cjs` / `work\test-desktop.py` / `work\desktop-selftest.js`：EXE セルフテスト（HEIC 変換・一括変換テスト対応）
- `work\test-measurement-fix.cjs` / `work\test-via-cdp.cjs`：写管屋互換（施工管理値 XMP）検証テスト

## 3. ビルドとテストの手順
開発フォルダ（`%USERPROFILE%\開発\メタデータ編集`）で実行します。
- ビルド（Node.js 環境）：`node .\work\build-desktop.cjs`
- ビルド（Python 環境）：`python .\work\build-desktop.py`
- アプリ実機テスト（Node.js 環境）：`node .\work\test-desktop.cjs`
- アプリ実機テスト（Python 環境・HEIC サンプル指定可）：`python .\work\test-desktop.py [HEICファイルパス]`
- 施工管理値 XMP 互換テスト：`node .\work\test-measurement-fix.cjs` のあと `node .\work\test-via-cdp.cjs`
- 公開 HTML 更新時は `outputs\JPEGメタデータ編集.html` をルート `index.html` へコピーすること（上記ビルドスクリプト内で自動同期済み）。

## 4. 引継ぎ（2026-12-30 OWNERDT）
### 終わったこと
- 自宅PC（HEIF / HEVC 拡張機能未導入環境）で HEIC ドロップ時に `0xC00D5212` エラーが出る問題を解消するため、`libheif-js` 1.23.7（WASM 版・LGPL-3.0）を `vendor\libheif\` に配置し、`outputs\写真メタデータ編集.exe` へ内蔵した。
- EXE 版の「写真取込（1枚変換）」および「画素数・変換タブの一括変換」を、OS 標準（WinRT）→ 内蔵 `libheif` デコーダーへ自動フォールバックするハイブリッド構成に改修した（一括変換は 1 件ごとの進捗表示にも対応）。
- HEIC（ISOBMFF）内の生 EXIF バイナリをそのまま抽出して変換後 JPEG へ移植する処理（JS・C# 両方）を追加し、回転後の向きに合わせて Orientation (`0x0112`) を `1` へ、寸法 (`0xA002` / `0xA003`) を実画素サイズへ正規化するようにした。
- ブラウザ版（GitHub Pages の `index.html` およびローカルの `outputs\JPEGメタデータ編集.html`）でも `./vendor/libheif/libheif-bundle.js` を動的読み込みして「写真取込（1枚変換）」および「画素数・変換タブの複数枚一括変換（個別JPEG保存・ZIPまとめて保存）」ができるようにし、HEIC ドロップ中のプレビュー枠表示も「JPEGへ変換しています…」に改善した。
- 「このアプリについて」ダイアログに `libheif-js` 1.23.7（LGPL-3.0）のライセンス・ソース案内を追記した。
- 専用アプリアイコン（深緑スクワークル×光学カメラレンズ×シャンパンゴールドアクセント）を作成し、EXE の実行ファイルアイコン・ウィンドウ／タスクバーアイコン（`work\app-icon.ico`）および HTML 版のファビコン（`<link rel="icon">`）に組み込んだ。
- Node.js 未導入PCでもビルド・テストできるよう `work\build-desktop.py`・`work\test-desktop.py` を追加し、`outputs\写真メタデータ編集.exe` を再ビルド（約 3.10 MB）した。
- 自宅PC（HEVC 拡張機能未導入）で、iPhone 11 Pro 実機撮影の EXIF 付き HEIC サンプルを用い、以下すべての実機テストで PASS を確認した：
  - EXE 版（WebView2 セルフテスト）：1枚変換・一括変換・縦位置表示（3024×4032）・EXIF 全項目引き継ぎ・ファイル更新日時の撮影日時同期（ミリ秒含む）
  - HTML 版（Edge ヘッドレス実機テスト・ローカル HTTP および `file://` 直接開きの両方）：1枚変換・複数枚一括変換・EXIF 引き継ぎ・ZIP 生成

### 途中のこと・未検証のこと
- **未検証**：利用者の実機写真（例：`2026-12-28 10.58.07.heic`）での動作確認（公開テスト用 iPhone 11 Pro HEIC では EXE 版・HTML 版ともに検証済み）。
- **未検証**：会社PC（HEVC 拡張機能導入済み環境）での WinRT 優先パス＋生 EXIF 移植の動作確認。
- **未検証**：GitHub Pages 本番 URL 公開後のアクセス確認（ローカル HTTP サーバー同等構成では検証済み）。
- **未検証**：実写管屋ソフトへの取り込みによる、施工管理値・CALS リサイズ後 JPEG・HEIC 変換後 JPEG の最終確認。
- **未送信（許可待ち）**：公開アプリのため、ふだんの置き場（`main`）への送信および OneDrive 配布先（`OneDrive - 株式会社　ハシックス\デスクトップ\プログラム\メタデータ編集`）への反映は未実施。

### 次にやること
1. 自宅PCで新しい `outputs\写真メタデータ編集.exe` を開き、実際の `.heic` ファイルで「写真取込」と「一括変換」の動作を確認する。
2. 問題なければ利用者の許可を得て GitHub のふだんの置き場（`main`）へ反映（または作業終了ランチャから送信）し、必要に応じて OneDrive 配布先も更新する。
3. 会社PCでも HEIC 変換（WinRT パス）と写管屋取り込みを確認する。

---

## 5. 過去の引継ぎ履歴（2026-12-27 KKDP）
- 開発環境を `開発\メタデータ編集` へ移行し、GitHub 公開リポジトリ作成・`アプリ一覧.txt` 登録を実施。
- 写管屋の施工管理値 XMP 正規化、最上部タブ・写真パン/ズーム、CALS リサイズ、WinRT HEIC 変換、HTML 版からの EXE ダウンロードボタンを実装。
