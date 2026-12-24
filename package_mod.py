from pathlib import Path
import struct,zlib,zipfile,json
root=Path(__file__).parent
manifest=json.loads((root/'manifest.json').read_text())
def chunk(kind,data):
    return struct.pack('>I',len(data))+kind+data+struct.pack('>I',zlib.crc32(kind+data)&0xffffffff)
rows=bytearray()
for y in range(256):
    rows.append(0)
    for x in range(256):
        c=(23,22,17)
        if 14<=x<=241 and 14<=y<=241:
            c=(37,33,27)
            if min(x-14,241-x,y-14,241-y)<3:c=(136,112,74)
        if 32<=x<=223 and 89<=y<=166:
            c=(48,42,33)
            if y in (89,90,165,166):c=(136,112,74)
            if (x-42)%28<2 and 145<=y<=158:c=(196,180,154)
        if 116<=x<=140 and 64<=y<=91 and abs(x-128)<=(91-y)*.5:c=(229,188,120)
        if 127<=x<=129 and 92<=y<=164:c=(229,188,120)
        rows.extend(c)
icon=b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',struct.pack('>IIBBBBB',256,256,8,2,0,0,0))+chunk(b'IDAT',zlib.compress(rows,9))+chunk(b'IEND',b'')
dist=root/'dist';dist.mkdir(exist_ok=True)
out=dist/('asboldyrev-ValheimNavigation-'+manifest['version_number']+'.zip')
with zipfile.ZipFile(out,'w',zipfile.ZIP_DEFLATED) as z:
    for name in ('manifest.json','README.md','LICENSE','CHANGELOG.md'):z.write(root/name,name)
    z.writestr('icon.png',icon)
    z.write(root/'src/bin/Release/net462/ValheimNavigation.dll','plugins/ValheimNavigation.dll')
with zipfile.ZipFile(out) as z:
    assert z.testzip() is None
    assert set(z.namelist())=={'manifest.json','README.md','LICENSE','CHANGELOG.md','icon.png','plugins/ValheimNavigation.dll'}
print(out)
