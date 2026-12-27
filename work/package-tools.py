from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
root=Path('outputs')
with ZipFile(root/'写真メタデータ編集ツール.zip','w',ZIP_DEFLATED) as z:
    z.write(root/'JPEGメタデータ編集.html','JPEGメタデータ編集.html')
    z.write(root/'photo-timestamp.ps1','photo-timestamp.ps1')
    z.write(root/'日時調整ツールを起動.cmd','start.cmd')
    z.writestr('はじめに.txt','写真の情報を編集する：JPEGメタデータ編集.html をEdgeやChromeで開いてください。\n更新日時を撮影日時に合わせる：start.cmd をダブルクリックし、保存した修正版JPEGをドロップしてください。\nZIPは先に「すべて展開」してください。元写真は保管してください。\n')
with ZipFile(root/'写真メタデータ編集ツール.zip') as z:
    assert z.testzip() is None
    assert z.read('photo-timestamp.ps1').startswith(b'\xef\xbb\xbf')
print('ZIP package verified.')
