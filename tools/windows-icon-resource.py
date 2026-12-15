"""Build the x64 COFF icon and DPI manifest resources linked by Go."""
from pathlib import Path
import struct
from PIL import Image

root = Path(__file__).resolve().parents[1] / "desktop/windows"
ico = root / "studio.ico"
im = Image.open(root / "logo-256.png").convert("RGBA")
im.save(ico, sizes=[(i,i) for i in (16,24,32,48,64,128,256)])
data = ico.read_bytes()
reserved, typ, count = struct.unpack_from("<HHH", data)
assert reserved == 0 and typ == 1 and count == 7
payloads, group = [], bytearray(struct.pack("<HHH", 0, 1, count))
for i in range(count):
    entry = data[6+16*i:22+16*i]
    size, offset = struct.unpack_from("<II", entry, 8)
    payload = data[offset:offset+size]
    assert len(payload) == size
    payloads.append(payload)
    group += entry[:12] + struct.pack("<H", i+2)
payloads.append(group)
# Manifest ID 1 (CREATEPROCESS_MANIFEST_RESOURCE_ID) enables DPI awareness
# before Go or WebView2 creates a window. Older Windows can use the fallback.
payloads.append(b"""<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
  <assemblyIdentity type="win32" name="LaFabrikPixels.DecalLabs" version="1.1.0.0" processorArchitecture="amd64"/>
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2, PerMonitor, System</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
""")
rsrc = bytearray()

def directory(ids):
    offset = len(rsrc)
    rsrc.extend(struct.pack("<IIHHHH", 0, 0, 0, 0, 0, len(ids)))
    for i in ids:
        rsrc.extend(struct.pack("<II", i, 0))
    return offset

def link(parent, i, child, folder=True):
    struct.pack_into("<I", rsrc, parent+20+8*i, child | (0x80000000 if folder else 0))

types = directory([3,14,24])
individual = directory(range(2,count+2))
link(types,0,individual)
langs = []
for i in range(count):
    branch = directory([0x409])
    langs.append(branch)
    link(individual,i,branch)
group_dir = directory([1])
link(types,1,group_dir)
branch = directory([0x409])
langs.append(branch)
link(group_dir,0,branch)
manifest_dir = directory([1])
link(types,2,manifest_dir)
branch = directory([0x409])
langs.append(branch)
link(manifest_dir,0,branch)
leaves = []
for branch in langs:
    leaf = len(rsrc)
    link(branch,0,leaf,False)
    leaves.append(leaf)
    rsrc.extend(b"\0"*16)
for offset, blob in zip(leaves,payloads):
    while len(rsrc) % 4:
        rsrc.extend(b"\0")
    struct.pack_into("<II",rsrc,offset,len(rsrc),len(blob))
    rsrc.extend(blob)
while len(rsrc) % 4:
    rsrc.extend(b"\0")
relocs = b"".join(struct.pack("<IIH", i, 0, 3) for i in leaves)
symbol_offset = 60+len(rsrc)+len(relocs)
header=struct.pack("<HHIIIHH",0x8664,1,0,symbol_offset,1,0,260)
section=struct.pack("<8sIIIIIIHHI",b".rsrc",0,0,len(rsrc),60,60+len(rsrc),0,len(leaves),0,0x40000040)
symbol=struct.pack("<8sIhHBB",b".rsrc",0,1,0,3,0)
(root/"rsrc_windows_amd64.syso").write_bytes(header+section+rsrc+relocs+symbol+struct.pack("<I",4))
