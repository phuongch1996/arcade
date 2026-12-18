"""Bake log-spaced spectral bands at 30 fps so streaming clips work without FFT on mobile."""
import wave, json, uuid
from pathlib import Path
import numpy as np

def bake(path):
    with wave.open(str(path)) as w:
        sr=w.getframerate()
        y=np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,2).mean(1)/32768
    points=np.arange(0,len(y),sr/30).astype(int)
    samples=np.lib.stride_tricks.sliding_window_view(np.pad(y,(1024,1024)),2048)[points]
    spectrum=np.abs(np.fft.rfft(samples*np.hanning(2048),axis=1))/512
    bins=np.fft.rfftfreq(2048,1/sr)
    bands=[]
    for hz in np.geomspace(44,10600,48):
        bins_in_range=abs(bins-hz)<max(16,hz*.13)
        bands.append(np.linalg.norm(spectrum[:,bins_in_range],axis=1))
    values=np.stack(bands,axis=1)
    db=20*np.log10(values+1e-6)
    gain=np.clip((db+60)/54,0,1)**1.65
    for i in range(1,len(gain)):
        gain[i]=np.maximum(gain[i],gain[i-1]*.82)
    data=np.pad(gain,((0,0),(1,1)),mode="edge")
    smooth=.25*data[:,:-2]+.5*data[:,1:-1]+.25*data[:,2:]
    target=path.parents[1]/'Spectrum'/(path.stem+'.bytes')
    target.parent.mkdir(exist_ok=True)
    target.write_bytes(np.round(smooth*255).astype('uint8').tobytes())
    assert smooth.shape[1]==48 and np.std(smooth.mean(axis=1))>.02
    print(path.stem,len(points),round(float(smooth.max()),2))

if __name__=='__main__':
    for path in Path('Assets/Resources/ArcadeArt/Audio/Tracks').glob('*.wav'): bake(path)
