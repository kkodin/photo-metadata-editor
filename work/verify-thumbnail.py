from PIL import Image
from pathlib import Path
import io, struct
source=Path(r'C:\Users\OWNER\Dropbox (個人用)\Documents\01_現場別書類\01_横浜市\令和07年度\金沢線配水\30_写真\01_立坑工\新しいフォルダー\2026-12-23 23.59.35.jpg')
saved=Path('work/thumbnail-saved.jpg')
with Image.open(source) as a,Image.open(saved) as b:
    x,y=a.getexif(),b.getexif()
    assert dict(x)==dict(y), 'IFD0 tags changed'
    for tag in [34665,34853]:
        if tag in x:
            assert dict(x.get_ifd(tag))==dict(y.get_ifd(tag)),f'EXIF IFD {tag} changed'
    raw=b.info['exif'][6:]
    endian='<' if raw[:2]==b'II' else '>'
    u16=lambda p: struct.unpack_from(endian+'H',raw,p)[0]
    u32=lambda p: struct.unpack_from(endian+'I',raw,p)[0]
    first=u32(4)
    second=u32(first+2+u16(first)*12)
    entries={u16(second+2+12*i):u32(second+2+12*i+8) for i in range(u16(second))}
    thumb=raw[entries[0x201]:entries[0x201]+entries[0x202]]
    with Image.open(io.BytesIO(thumb)) as im:
        im.load()
        assert im.format=='JPEG' and im.size==(160,120)
print('PASS: Pillow independently reads unchanged original EXIF tags and a valid 160x120 embedded JPEG thumbnail.')
