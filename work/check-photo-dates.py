import sys
from pathlib import Path
from datetime import datetime
from PIL import Image
sys.stdout.reconfigure(encoding='utf-8')
path=Path(r'C:\Users\OWNER\Dropbox (個人用)\Documents\01_現場別書類\01_横浜市\令和07年度\金沢線配水\30_写真\01_立坑工\新しいフォルダー\2026-12-23 23.59.35.jpg')
with Image.open(path) as image:
    exif=image.getexif()
    nested=exif.get_ifd(34665)
    print('EXIF DateTimeOriginal:',nested.get(36867))
    print('EXIF DateTime:',exif.get(306))
print('Windows LastWriteTime:',datetime.fromtimestamp(path.stat().st_mtime).isoformat())
try:
    import fitz
    doc=fitz.open(r'C:\Kentem\デキスパート PDF マニュアル\写管屋\dsk_manual.pdf')
    for n in [10,21]:
        doc[n].get_pixmap(matrix=fitz.Matrix(1.2,1.2)).save(f'work/manual-page-{n+1}.png')
    print('Manual pages rendered.')
except ImportError:
    import pypdfium2 as pdfium
    doc=pdfium.PdfDocument(r'C:\Kentem\デキスパート PDF マニュアル\写管屋\dsk_manual.pdf')
    for n in [10,21]:
        doc[n].render(scale=1.3).to_pil().save(f'work/manual-page-{n+1}.png')
    print('Manual pages rendered with PDFium.')
