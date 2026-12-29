import os
import shutil
import struct
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)

TEST_ROOT = os.path.abspath('work/desktop-test')
PROFILE = os.path.abspath('work/desktop-test-profile')
os.makedirs(TEST_ROOT, exist_ok=True)


def make_exif_segment(dt_ascii='2026:12:28 10:58:07', orientation=1, width=1600, height=1200):
    # Minimal valid TIFF/EXIF (Little Endian) with Make, Model, Orientation, ExifIFD(DateTimeOriginal, OffsetTimeOriginal)
    # Header: II*\0 + offset(8)
    # IFD0: 4 entries (0x010F Make, 0x0110 Model, 0x0112 Orientation, 0x8769 ExifIFD)
    make = b'TestCam\x00'
    model = b'TestModel\x00'
    dt = dt_ascii.encode('ascii') + b'\x00'
    tz = b'+09:00\x00'
    # Layout:
    # 0..7: TIFF header
    # 8..59: IFD0 (2 + 4*12 + 4 = 54 bytes -> 8..61)
    ifd0_off = 8
    make_off = 62
    model_off = make_off + len(make)
    exif_ifd_off = (model_off + len(model) + 1) & ~1
    # ExifIFD: 4 entries (0x9003 DateTimeOriginal, 0x9011 OffsetTimeOriginal, 0xA002 PixelX, 0xA003 PixelY)
    # size: 2 + 4*12 + 4 = 54 bytes
    dt_off = exif_ifd_off + 54
    tz_off = dt_off + len(dt)

    tiff = bytearray(tz_off + len(tz))
    tiff[0:8] = struct.pack('<2sHI', b'II', 42, ifd0_off)

    def write_entry(buf, pos, tag, typ, count, val):
        buf[pos:pos + 12] = struct.pack('<HHII', tag, typ, count, val)

    struct.pack_into('<H', tiff, ifd0_off, 4)
    write_entry(tiff, ifd0_off + 2 + 0 * 12, 0x010F, 2, len(make), make_off)
    write_entry(tiff, ifd0_off + 2 + 1 * 12, 0x0110, 2, len(model), model_off)
    write_entry(tiff, ifd0_off + 2 + 2 * 12, 0x0112, 3, 1, orientation)
    write_entry(tiff, ifd0_off + 2 + 3 * 12, 0x8769, 4, 1, exif_ifd_off)
    struct.pack_into('<I', tiff, ifd0_off + 2 + 4 * 12, 0)

    tiff[make_off:make_off + len(make)] = make
    tiff[model_off:model_off + len(model)] = model

    struct.pack_into('<H', tiff, exif_ifd_off, 4)
    write_entry(tiff, exif_ifd_off + 2 + 0 * 12, 0x9003, 2, len(dt), dt_off)
    write_entry(tiff, exif_ifd_off + 2 + 1 * 12, 0x9011, 2, len(tz), tz_off)
    write_entry(tiff, exif_ifd_off + 2 + 2 * 12, 0xA002, 4, 1, width)
    write_entry(tiff, exif_ifd_off + 2 + 3 * 12, 0xA003, 4, 1, height)
    struct.pack_into('<I', tiff, exif_ifd_off + 2 + 4 * 12, 0)

    tiff[dt_off:dt_off + len(dt)] = dt
    tiff[tz_off:tz_off + len(tz)] = tz

    payload = b'Exif\x00\x00' + bytes(tiff)
    return struct.pack('>BBH', 0xFF, 0xE1, len(payload) + 2) + payload


def make_xmp_segment():
    xml = (
        '<x:xmpmeta xmlns:x="adobe:ns:meta/">'
        '<rdf:RDF xmlns:rdf="http://www.w3.org/1999/02/22-rdf-syntax-ns#">'
        '<rdf:Description rdf:about="" '
        'xmlns:photo="http://dcpadv.org/schema/3.0/photoinfo" '
        'photo:ConstructionName="テスト工事" photo:Title="テスト説明"/>'
        '</rdf:RDF></x:xmpmeta>'
    ).encode('utf-8')
    payload = b'http://ns.adobe.com/xap/1.0/\x00' + xml
    return struct.pack('>BBH', 0xFF, 0xE1, len(payload) + 2) + payload


def ensure_source_jpeg(path):
    raw_tmp = path + '.raw.jpg'
    ps = (
        "Add-Type -AssemblyName System.Drawing; "
        "$bmp = New-Object System.Drawing.Bitmap(1600, 1200); "
        "$g = [System.Drawing.Graphics]::FromImage($bmp); "
        "$g.Clear([System.Drawing.Color]::FromArgb(40, 120, 95)); "
        "$g.Dispose(); "
        f"$bmp.Save('{raw_tmp}', [System.Drawing.Imaging.ImageFormat]::Jpeg); "
        "$bmp.Dispose()"
    )
    subprocess.run(['powershell', '-NoProfile', '-Command', ps], check=True)
    raw = open(raw_tmp, 'rb').read()
    os.remove(raw_tmp)
    assert raw[:2] == b'\xFF\xD8'
    merged = raw[:2] + make_exif_segment() + make_xmp_segment() + raw[2:]
    with open(path, 'wb') as f:
        f.write(merged)


src_jpg = os.path.join(TEST_ROOT, 'source.jpg')
ensure_source_jpeg(src_jpg)
shutil.copyfile(src_jpg, os.path.join(TEST_ROOT, 'date-only.jpg'))

heic_arg = sys.argv[1] if len(sys.argv) > 1 else None
sample_heic = os.path.join(TEST_ROOT, 'sample.heic')
if heic_arg and os.path.exists(heic_arg):
    shutil.copyfile(heic_arg, sample_heic)
elif os.path.exists(sample_heic) and not heic_arg:
    os.remove(sample_heic)

batch_out = os.path.join(TEST_ROOT, 'batch-out')
if os.path.exists(batch_out):
    shutil.rmtree(batch_out)

result_txt = os.path.join(TEST_ROOT, 'result.txt')
if os.path.exists(result_txt):
    os.remove(result_txt)

exe = os.path.abspath(r'outputs\写真メタデータ編集.exe')
proc = subprocess.run([exe, '--profile', PROFILE, '--self-test', TEST_ROOT], timeout=70)
print('Exit code:', proc.returncode)
if os.path.exists(result_txt):
    text = open(result_txt, 'r', encoding='utf-8-sig').read()
    print(text)
    if proc.returncode != 0 or not text.startswith('PASS'):
        sys.exit(1)
else:
    print('FAIL: no result.txt')
    sys.exit(1)
