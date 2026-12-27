from pypdf import PdfReader
from pathlib import Path
import sys
sys.stdout.reconfigure(encoding='utf-8')
paths = [Path(r'C:\Kentem\デキスパート PDF マニュアル\写管屋\dsk_manual.pdf'), Path(r'C:\Kentem\デキスパート PDF マニュアル\写管屋XMLビューア\dskview_sousa.pdf')]
for path in paths:
    print('\nMANUAL', path.name)
    reader = PdfReader(path)
    print('Pages', len(reader.pages))
    for i, page in enumerate(reader.pages):
        text = page.extract_text() or ''
        if any(term in text for term in ('信憑性', '改ざん', '改竄', '画像加工', 'ファイルの更新日')):
            print('\nPDF PAGE', i + 1)
            print(text)
