"""Render the seven Beat Blocks pieces and their matching eighth-note charts.
Run from the project root with Python 3 and NumPy. No audio files are read.
"""
import json, hashlib, wave
from pathlib import Path
import numpy as np
from vocals import sing, LINES
from spectrum import bake

SR = 32000
TAU = 2 * np.pi
# title, tempo, tonic, scale, four chord roots, two eight-beat melodic phrases,
# offbeat accents for each bar, voice
SONGS = [
    ("Apricot Arcade", 120, 60, "major", [0,4,5,3], "02465421" "32045764", [5,2,9,6], "pluck"),
    ("Velvet Circuit", 138, 57, "minor", [0,5,2,6], "74023542" "63021420", [10,5,12,3], "bell"),
    ("Lagoon Letters", 104, 62, "major", [3,0,1,4], "56742032" "13465742", [4,9,2,5], "mallet"),
    ("Ember Relay", 144, 55, "minor", [0,6,3,5], "03473024" "26542410", [13,6,11,4], "pulse"),
    ("Paper Comets", 128, 65, "major", [0,2,3,4], "42013467" "54275132", [3,10,4,9], "glass"),
    ("Night Orchard", 154, 59, "minor", [5,3,0,6], "26435762" "07324130", [5,12,10,3], "reed"),
    ("Lemon Lanterns", 112, 63, "major", [0,5,1,4], "04235421" "60754210", [2,5,8,6], "keys"),
]
OUT = Path("Assets/Resources/ArcadeArt/Audio/Tracks")
BOOK = Path("Assets/Resources/ArcadeLevels/LevelSets.json")

def render(index, song):
    title,bpm,tonic,mode,roots,phrase,accents,voice = song
    scale = [0,2,4,5,7,9,11] if mode=="major" else [0,2,3,5,7,8,10]
    beat = 60/bpm
    rng = np.random.default_rng(8219 + index)
    # Two bars of introduction, twenty playable bars, then the closing chord.
    mix = np.zeros((round((88*beat + 2.4)*SR),2))
    def put(at, y, pan=0, echo=False):
        y *= np.minimum(1, np.arange(len(y))[::-1]/(SR*.018))
        def place(t, gain, p):
            start = round(t*beat*SR)
            dst = mix[start:start+len(y)]
            dst += y[:len(dst),None]*gain*np.sqrt([1-p,1+p])
        place(at,1,pan)
        if echo:
            place(at+.75,.17,-pan*.7)
            place(at+1.5,.065,pan*.6)

    def tone(at,degree,length,amp,kind,pan=0):
        midi=tonic+12*(degree//7)+scale[degree%7]
        freq=440*2**((midi-69)/12)
        t=np.arange(round(SR*beat*length))/SR
        phase=TAU*freq*t
        attack=.005
        if kind=="pad":
            attack=.12
            y=(np.sin(phase*.997)+np.sin(phase*1.003)+.32*np.sin(2*phase))*.45
            y*=np.minimum(1,(length*beat-t)/.17)
        elif kind=="bass":
            y=np.tanh(1.25*np.sin(phase)+.33*np.sin(2*phase)+.15*np.sin(3*phase))
            y*=np.exp(-2*t)
        else:
            ratio,depth,rate={
                "pluck":(2,1.4,5), "bell":(3.01,1.7,3.9), "mallet":(4,.85,6),
                "pulse":(1,2,4), "glass":(2.005,1.2,3.3), "reed":(1,.7,3),
                "keys":(2,.55,3.4)}[kind]
            y=np.sin(phase+depth*np.sin(ratio*phase)*np.exp(-12*t))
            y+=.24*np.sin(phase*2.002)+.1*np.sin(3*phase)
            if kind in ("pulse","reed"):
                y+=.36*np.sin(phase*1.006)
            if kind=="keys":
                y+=.32*np.sin(phase*.999)+.14*np.sin(phase*4.011)*np.exp(-9*t)
            y*=np.exp(-rate*t)
        put(at,y*amp*np.minimum(1,t/attack),pan,kind not in ("pad","bass"))

    def drum(at,kind,amp):
        t=np.arange(int(SR*.36))/SR
        noise=rng.normal(0,1,len(t))
        hi=np.diff(noise,prepend=0)
        if kind=="kick":
            y=np.sin(TAU*(49*t+2.65*(1-np.exp(-49*t))))*np.exp(-12*t)
            y+=.07*noise*np.exp(-200*t)
        elif kind=="snare":
            y=(.44*noise+.5*np.sin(TAU*183*t))*np.exp(-21*t)
        else:
            y=hi*np.exp(-t*(32 if kind=="open" else 76))
        put(at,y*amp,.23 if kind=="hat" else 0)

    lanes=[]
    # Sparser bridge and rising drum fill before the last chorus.
    for bar in range(22):
        b=bar*4
        section=(bar-2)//4
        root=roots[(bar-2)%4] if bar>=2 else [0,4][bar]
        if section==2: root=roots[(bar+1)%4]
        for d,p in zip((0,2,4),(-.55,0,.55)):
            tone(b,root+d-7,4.2,.098,"pad",p)
        if bar<2:
            for i in range(4):
                tone(b+i,root+[0,2,4,2][i],1.25,.16,voice,.24*(-1)**i)
                drum(b+i,"hat",.035+.009*i)
            continue
        for i in range(4):
            at=b+i
            if section!=2 or i in (0,3):
                if i==0 or (index in (0,3,4) or i==2):
                    drum(at,"kick",.64)
                if i in (1,3): drum(at,"snare",.35)
                tone(at+(.5 if index in (0,3,4) else 0),root-14+(4 if i==3 else 0),.68,.32,"bass")
            if bar in (9,17) and i>=2:
                for k in range(4):
                    drum(at+.25*k,"snare",.038+.022*(k+4*(i-2)))
            if section==4 and i in (1,3):
                drum(at+.75,"kick",.36)
            drum(at+.5,"open" if i==3 else "hat",.052)
            if section>=3: drum(at,"hat",.03)
            d=int(phrase[(bar%4)*4+i])
            if section==1 and i%2: d+=2
            if section==2: d-=2
            if section==3 and i==3: d+=3
            if bar==21: d=[4,3,1,0][i]
            accented=accents[bar%4] & (1<<i)
            for j in range(2):
                if j and (not accented or (bar==21 and i==3)):
                    lanes.append("-")
                    continue
                n=d if not j else d+(2 if (bar+i)%2 else -1)
                lane=(n+index)%4
                if lanes and lanes[-1]==str(lane): lane=(lane+1)%4
                lanes.append(str(lane))
                tone(at+j*.5,n,.69 if j else 1.12,(.07 if j else .10) if section!=2 else .04,voice,(lane-1.5)*.22)
            if section in (1,3,4) and i in (1,3):
                tone(at+.5,root+2,1,.1,"pluck",-.48)
    for d in (-14,-7,0,2,4,7): tone(88,d,4,.14,voice)
    # Ease off the backing track before each chorus and duck on the beat.
    pos=np.arange(len(mix))/(SR*beat)
    pump=1-.22*np.exp(-9*(pos%1))
    mix*=pump[:,None]
    sing(index,beat,SR,tonic,scale,put)
    mix*=np.minimum(1,np.arange(len(mix))[::-1,None]/SR)
    mix=np.tanh(mix*1.45)
    mix*=min(.91/np.max(abs(mix)),.19/np.sqrt(np.mean(mix**2)))
    name=title.lower().replace(" ","_")
    path=OUT/(name+".wav")
    with wave.open(str(path),"wb") as f:
        f.setparams((2,2,SR,0,"NONE","not compressed"))
        f.writeframes((mix*32767).round().astype("<i2").tobytes())
    bake(path)
    print(title,bpm,round(len(mix)/SR,2),hashlib.sha256(path.read_bytes()).hexdigest(),flush=True)
    return dict(label=title,content=index),dict(audio=name,bpm=bpm,leadBeats=8,chart="".join(lanes),lyrics=LINES[index])

if __name__=="__main__":
    OUT.mkdir(parents=True,exist_ok=True)
    book=json.loads(BOOK.read_text(encoding="utf-8-sig"))
    presets,tracks=zip(*(render(i,song) for i,song in enumerate(SONGS)))
    next(g for g in book["games"] if g["game"]=="Rhythm")["presets"]=presets
    book["rhythmTracks"]=tracks
    BOOK.write_text(json.dumps(book,indent=2,ensure_ascii=False)+"\n",encoding="utf-8")
