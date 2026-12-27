"""Table S1 of Pinhasi, Fort and Ammerman (2005): the sites with their calibrated dates and the ten probable centres of origin.

The paper's Text S1 says what the columns are: J (index 9 here) "Uncal C14 BP" is the raw radiocarbon age, L (index 11) "CAL C14 BP" the calibrated
one. Calendar year = 1950 minus the calibrated age. The 30 rows from Arabia are left out: there the column L holds the raw age plus 1950, to the year,
which is no calibration. What is left are the 735 sites of the paper's own analysis.
"""
import json
import pathlib
import struct
import urllib.request

RAW = pathlib.Path.home() / ".cache/why2-laws/raw/farming"
OUT = pathlib.Path(pathlib.Path(__file__).resolve().parents[1] / "data/farming.json")


def get(name, url):
    """The file as it came, fetched once."""
    RAW.mkdir(parents=True, exist_ok=True)
    if not (RAW / name).exists():
        with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "generic-client"}), timeout=120) as r:
            (RAW / name).write_bytes(r.read())
    return RAW / name


def records(path):
    """The records of an old Excel file (there is no reader installed)."""
    b=open(path,'rb').read()
    ss=1<<struct.unpack_from('<H',b,30)[0]
    sec=lambda n:b[512+n*ss:512+(n+1)*ss]
    nfat,dirstart=struct.unpack_from('<II',b,44)
    difat=list(struct.unpack_from('<109I',b,76))[:nfat]
    fat=[x for s in difat for x in struct.unpack('<%dI'%(ss//4),sec(s))]
    def chain(s):
        out=[]
        while s<0xFFFFFFF0: out.append(sec(s)); s=fat[s]
        return b''.join(out)
    d=chain(dirstart)
    for i in range(0,len(d),128):
        name=d[i:i+64].decode('utf-16le').split('\0')[0]
        if name in('Workbook','Book'):
            start,size=struct.unpack_from('<II',d,i+116); w=chain(start)[:size]
    recs=[];p=0
    while p+4<=len(w):
        t,n=struct.unpack_from('<HH',w,p); recs.append((t,w[p+4:p+4+n])); p+=4+n
    return recs

def sheets(path):
    recs=records(path)
    strs=[];sh=[];cur=None
    for k,(t,d) in enumerate(recs):
        if t==0xfc:
            segs=[d[8:]];j=k+1
            while recs[j][0]==0x3c: segs.append(recs[j][1]); j+=1
            n=struct.unpack_from('<I',d,4)[0]; s=0;p=0
            def take(m):
                nonlocal s,p
                out=segs[s][p:p+m];p+=len(out)
                while len(out)<m:
                    s+=1;p=0; x=segs[s][p:p+m-len(out)];p+=len(x);out+=x
                if p>=len(segs[s]) and s+1<len(segs): s+=1;p=0
                return out
            for _ in range(n):
                cch,fl=struct.unpack('<HB',take(3))
                rich=struct.unpack('<H',take(2))[0] if fl&8 else 0
                ext=struct.unpack('<I',take(4))[0] if fl&4 else 0
                wide=fl&1;txt=''
                while cch:
                    room=(len(segs[s])-p)//(2 if wide else 1)
                    if room==0:
                        s+=1;p=0;wide=segs[s][0]&1;p=1;continue
                    m=min(cch,room);raw=segs[s][p:p+m*(2 if wide else 1)];p+=len(raw)
                    txt+=raw.decode('utf-16le' if wide else 'latin-1');cch-=m
                if rich: take(4*rich)
                if ext: take(ext)
                strs.append(txt)
        if t==0x809 and d[2:4]==b'\x10\x00': cur={};sh.append(cur)
        if cur is None: continue
        if t==0x203: r,c=struct.unpack_from('<HH',d); cur[r,c]=struct.unpack_from('<d',d,6)[0]
        def rk(v):
            x=struct.unpack('<d',struct.pack('<Q',(v&0xfffffffc)<<32))[0] if not v&2 else float(struct.unpack('<i',struct.pack('<I',v))[0]>>2)
            return x/100 if v&1 else x
        if t==0x27e: r,c,_,v=struct.unpack_from('<HHHI',d); cur[r,c]=rk(v)
        if t==0xbd:
            r,c=struct.unpack_from('<HH',d)
            for i in range((len(d)-6)//6): cur[r,c+i]=rk(struct.unpack_from('<I',d,6+6*i)[0])
        if t==0xfd: r,c,_,i=struct.unpack_from('<HHHI',d); cur[r,c]=strs[i]
    return sh


x = sheets(get("table_s1.xls", "https://journals.plos.org/plosbiology/article/file?type=supplementary&id=10.1371/journal.pbio.0030410.st001"))[0]
rows = [[x.get((r, c), "") for c in range(12)] for r in range(max(r for r, _ in x) + 1)]
# the ten probable centres are the ten "centre" rows that carry a name of their own (the other 25 are points of a grid, "HOA1" to "HOA25")
centres = [[r[3], r[1], r[2]] for r in rows if r[0] == "centre" and not str(r[3]).startswith("HOA")]
assert rows[1][9] == "Uncal C14 BP" and rows[1][11] == "CAL C14 BP", "the columns are not where they were"
assert all(r[11] == r[9] + 1950 for r in rows if r[0] == "SITE" and r[4] == "Arabia"), "the Arabian rows have changed: look at them again"
sites = [[round(r[1], 3), round(r[2], 3), round(1950 - r[11])] for r in rows if r[0] == "SITE" and r[4] != "Arabia"]
print(len(centres), "centres,", len(sites), "sites of", sum(r[0] == "SITE" for r in rows))
OUT.parent.mkdir(exist_ok=True)
OUT.write_text(json.dumps(dict(centres=centres, sites=sites), ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
