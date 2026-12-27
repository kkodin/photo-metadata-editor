from pathlib import Path
import xml.etree.ElementTree as ET
import sys
sys.stdout.reconfigure(encoding='utf-8')
base=Path(r'C:\Users\OWNER\Dropbox (個人用)\Documents\01_現場別書類\01_横浜市\令和07年度\金沢線配水\30_写真\01_立坑工')
paths=[base/'立坑埋戻工'/'上層路盤'/'2026-12-23 23.59.35.jpg',*list((base/'新しいフォルダー').glob('*.jpg'))]
for path in paths:
    data=path.read_bytes();pos=2;xmp=None
    while pos<len(data):
        assert data[pos]==255
        while data[pos]==255:pos+=1
        marker=data[pos];pos+=1
        length=int.from_bytes(data[pos:pos+2],'big');payload=data[pos+2:pos+length];pos+=length
        if marker==225 and payload.startswith(b'http://ns.adobe.com/xap/1.0/\x00'):xmp=payload.split(b'\x00',1)[1]
        if marker==218:break
    print('\n',path.parent.name,path.name)
    if xmp:
        root=ET.fromstring(xmp)
        for element in root.iter():
            if element.tag.endswith('}Measurements'):
                print(ET.tostring(element,encoding='unicode'))
