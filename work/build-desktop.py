import os
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)

with open('outputs/JPEGメタデータ編集.html', 'r', encoding='utf-8') as f:
    html = f.read()

with open('index.html', 'w', encoding='utf-8', newline='') as f:
    f.write(html)

with open('work/desktop-adapter.js', 'r', encoding='utf-8') as f:
    adapter = f.read()

if '</html>' not in html:
    raise RuntimeError('outputs/JPEGメタデータ編集.html に </html> が見つかりません。')

desktop_html = html.replace('</html>', '<script>' + adapter + '</script></html>', 1)
with open('work/desktop-editor.html', 'w', encoding='utf-8', newline='') as f:
    f.write(desktop_html)

sdk = 'work/webview2-sdk'
core = sdk + '/lib/net45/Microsoft.Web.WebView2.Core.dll'
forms = sdk + '/lib/net45/Microsoft.Web.WebView2.WinForms.dll'
heif = 'vendor/libheif'
compiler = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
fx = r'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
winmd = r'C:\Windows\System32\WinMetadata'

args = [
    compiler,
    '/nologo',
    '/utf8output',
    '/codepage:65001',
    '/target:winexe',
    '/platform:x64',
    '/optimize+',
    r'/win32icon:work\app-icon.ico',
    r'/out:outputs\写真メタデータ編集.exe',
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll',
    '/r:' + fx + r'\System.Runtime.dll',
    '/r:' + fx + r'\System.Runtime.InteropServices.WindowsRuntime.dll',
    '/r:' + winmd + r'\Windows.Foundation.winmd',
    '/r:' + winmd + r'\Windows.Storage.winmd',
    '/r:' + winmd + r'\Windows.Graphics.winmd',
    '/r:' + core.replace('/', '\\'),
    '/r:' + forms.replace('/', '\\'),
    '/resource:' + core.replace('/', '\\') + ',Microsoft.Web.WebView2.Core.dll',
    '/resource:' + forms.replace('/', '\\') + ',Microsoft.Web.WebView2.WinForms.dll',
    '/resource:' + (sdk + '/runtimes/win-x64/native/WebView2Loader.dll').replace('/', '\\') + ',WebView2Loader.dll',
    r'/resource:work\desktop-editor.html,editor.html',
    r'/resource:work\desktop-selftest.js,selftest.js',
    '/resource:' + (sdk + '/LICENSE.txt').replace('/', '\\') + ',LICENSE.txt',
    '/resource:' + (sdk + '/NOTICE.txt').replace('/', '\\') + ',NOTICE.txt',
    '/resource:' + (heif + '/libheif-bundle.js').replace('/', '\\') + ',libheif-bundle.js',
    '/resource:' + (heif + '/LICENSE.txt').replace('/', '\\') + ',libheif-LICENSE.txt',
    '/resource:' + (heif + '/NOTICE.txt').replace('/', '\\') + ',libheif-NOTICE.txt',
    r'work\PhotoMetadataDesktop.cs',
]

proc = subprocess.run(args, capture_output=True, text=True, encoding='utf-8', errors='replace')
if proc.stdout:
    sys.stdout.write(proc.stdout)
if proc.stderr:
    sys.stderr.write(proc.stderr)
if proc.returncode != 0:
    sys.exit(proc.returncode)

exe_size = os.path.getsize(r'outputs\写真メタデータ編集.exe')
print(f'Single-file desktop EXE built ({exe_size:,} bytes).')
