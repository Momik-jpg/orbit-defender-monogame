from ctypes import CDLL,c_char_p,c_void_p,c_ulong,c_int,c_uint,c_ubyte
from io import BytesIO
from pathlib import Path
import re, subprocess, time
from PIL import Image

x=CDLL('libX11.so.6')
xt=CDLL('libXtst.so.6')
def func(lib,name,args,out=c_int):
    f=getattr(lib,name); f.argtypes=args; f.restype=out; return f
d=func(x,'XOpenDisplay',[c_char_p],c_void_p)(None)
assert d
root=func(x,'XDefaultRootWindow',[c_void_p],c_ulong)(d)
create=func(x,'XCreateSimpleWindow',[c_void_p,c_ulong,c_int,c_int,c_uint,c_uint,c_uint,c_ulong,c_ulong],c_ulong)
mapwin=func(x,'XMapWindow',[c_void_p,c_ulong])
focus=func(x,'XSetInputFocus',[c_void_p,c_ulong,c_int,c_ulong])
sync=func(x,'XSync',[c_void_p,c_int])
getkey=func(x,'XKeysymToKeycode',[c_void_p,c_ulong],c_ubyte)
fakekey=func(xt,'XTestFakeKeyEvent',[c_void_p,c_uint,c_int,c_ulong])
ret=getkey(d,0xff0d)
def key(down):
    assert fakekey(d,ret,down,0)
    sync(d,0)
def setfocus(wid):
    focus(d,wid,1,0);sync(d,0);time.sleep(.15)
def wait(fn, what, seconds=5):
    stop=time.monotonic()+seconds
    while time.monotonic()<stop:
        result=fn()
        if result: return result
        time.sleep(.08)
    raise AssertionError(what)
def game_window():
    output=subprocess.check_output(['xwininfo','-root','-tree'],text=True)
    m=re.search(r'(0x[0-9a-f]+) "Orbit Defender - Andrin Portfolio"',output)
    return int(m[1],16) if m else None

text=(Path(__file__).resolve().parents[1] / 'OrbitDefenderGame.cs').read_text()
font={m[1]:re.findall(r'"([01]{5})"',m[2]) for m in re.finditer(r"\['(.)'\] = new\[\] \{([^}]+)\}",text)}
def mask(im,word,y,scale,color):
    w,h=im.size
    left=(w-(6*len(word)-1)*scale)//2
    hits=[]
    for i,ch in enumerate(word):
        for row,line in enumerate(font[ch]):
            for j,cell in enumerate(line):
                xy=(left+(i*6+j)*scale+scale//2,y+row*scale+scale//2)
                if cell=='1': hits.append(im.getpixel(xy)==color)
    return sum(hits) >= len(hits)*.99
def snap(wid):
    data=subprocess.check_output(['import','-window',hex(wid),'png:-'])
    return Image.open(BytesIO(data)).convert('RGB')
def status(wid,expected):
    im=snap(wid)
    if mask(im,'PAUSE',im.height//2-25,4,(255,255,255)): label='pause'
    elif mask(im,'ORBIT DEFENDER',120,4,(156,226,255)): label='menu' # Only used as a negative diagnostic.
    elif any(px==(255,255,255) for px in im.crop((22,16,120,29)).getdata()): label='playing'
    else: label='unknown'
    return im if label==expected else None

game=subprocess.Popen(['dotnet','bin/Release/net8.0/10-orbit-defender-monogame.dll'])
try:
    wid=wait(game_window,'native SDL window missing',9)
    initial=wait(lambda:status(wid,'menu'),'could not observe the initial menu')
    other=create(d,root,1260,740,130,115,0,0,0)
    mapwin(d,other); sync(d,0)
    setfocus(wid)
    key(1);time.sleep(.17);key(0)
    wait(lambda:status(wid,'playing'),'Enter did not start the run')
    setfocus(other)
    im=wait(lambda:status(wid,'pause'),'focus loss did not show PAUSE')
    im.save('orbit-native-focus-paused.png')
    print('Real X11 window focus loss shows the in-game PAUSE overlay.',flush=True)
    key(1);time.sleep(.15)
    setfocus(wid)
    time.sleep(.45)
    assert status(wid,'pause'), 'holding Enter across refocus resumed the run'
    key(0);time.sleep(.25)
    assert status(wid,'pause'), 'releasing held Enter resumed the run'
    key(1);time.sleep(.15);key(0)
    im=wait(lambda:status(wid,'playing'),'fresh Enter did not resume the run')
    im.save('orbit-native-focus-resumed.png')
    print('The held key across refocus did not resume; a fresh Enter resumed the native frame.',flush=True)
finally:
    key(0)
    game.terminate()
    try:game.wait(timeout=5)
    except subprocess.TimeoutExpired:game.kill()
