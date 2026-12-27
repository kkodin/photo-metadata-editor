from pathlib import Path
from PIL import Image
import hashlib,datetime
root=Path('work/desktop-test')
source=(root/'source.jpg').read_bytes()
date_only=(root/'date-only.jpg').read_bytes()
saved=(root/'saved.jpg').read_bytes()
assert source==date_only, 'Timestamp-only operation changed file bytes'
def scan(data):
    pos=2
    while pos<len(data):
        start=pos
        assert data[pos]==255
        while data[pos]==255: pos+=1
        marker=data[pos];pos+=1
        if marker==218:return data[start:]
        size=int.from_bytes(data[pos:pos+2],'big');pos+=size
    raise AssertionError('No image scan')
assert scan(source)==scan(saved),'Desktop save recompressed image'
with Image.open(root/'source.jpg') as a,Image.open(root/'saved.jpg') as b:
    assert dict(a.getexif())==dict(b.getexif()), 'Original EXIF tags changed'
    exif=b.getexif().get_ifd(34665)
    timestamp=exif[36867]
    target=datetime.datetime.strptime(timestamp,'%Y:%m:%d %H:%M:%S')
    for name in ['saved.jpg','date-only.jpg']:
        actual=datetime.datetime.fromtimestamp((root/name).stat().st_mtime)
        assert abs((actual-target).total_seconds())<1, f'Timestamp mismatch: {name}'
print('PASS: timestamp-only file byte exact; native save preserves compressed image and original EXIF; both native timestamps match capture time.')
