"""Sung hooks. Additive glottal harmonics through moving vocal resonances.
No external voice, sample, model or network dependency."""
import numpy as np

# Each line spans two bars. The beat positions are shared with the lyric display.
LINES = [
 ("We glow in the dark","Feel the light in me","You and I can fly","Up into the sky"),
 ("Ride the neon wave","Hear the city breathe","Follow me tonight","Run into the light"),
 ("Blue waves on my feet","You sing to the sea","Send a wave to me","Carry me away"),
 ("Run into the fire","We can rise again","Feel the heat in me","We will never fade"),
 ("We fly over rooftops","Paper wings unfold","Follow every star","We can fly so far"),
 ("Moon above the trees","Whisper in my ear","Stay until the dawn","I can hear you here"),
 ("Light a little flame","Hold it up for me","Watch the lanterns rise","Gold across the sky")]
# onset : vowel movement : coda. Hyphenated words occupy multiple notes.
WORDS = {
 'we':'w:i','glow':'gl:ou','in':':I:n','the':'d:e','dark':'d:aR:k','feel':'f:i:l','light':'l:ai:t',
 'me':'m:i','you':'y:u','and':':A:nd','i':':ai','can':'k:A:n','fly':'fl:ai','up':':a:p',
 'into':':I:n t:u','sky':'sk:ai','ride':'r:ai:d','neon':'n:i :o:n','wave':'w:ei:v',
 'hear':'h:iR','city':'s:I t:i','breathe':'br:i:v','follow':'f:o l:ou','tonight':'t:e n:ai:t',
 'run':'r:a:n','blue':'bl:u','waves':'w:ei:vs','on':':o:n','my':'m:ai','feet':'f:i:t',
 'sing':'s:I:n','to':'t:u','sea':'s:i','send':'s:E:nd','a':':e','carry':'k:A r:i',
 'away':':e w:ei','fire':'f:aiR','rise':'r:ai:z','again':':e g:E:n','heat':'h:i:t',
 'will':'w:I:l','never':'n:E v:eR','fade':'f:ei:d','over':':ou v:eR','rooftops':'r:u:f t:o:ps',
 'paper':'p:ei p:eR','wings':'w:I:ns','unfold':':a:n f:ou:ld','every':':E:v r:i','star':'st:aR',
 'so':'s:ou','far':'f:aR','moon':'m:u:n','above':':e b:a:v','trees':'tr:i:z','whisper':'w:I:s p:eR',
 'ear':':iR','stay':'st:ei','until':':a:n t:I:l','dawn':'d:o:n','here':'h:iR','little':'l:I t:e:l',
 'flame':'fl:ei:m','hold':'h:ou:ld','it':':I:t','for':'f:oR','watch':'w:o:sh','lanterns':'l:A:n t:eR:ns',
 'gold':'g:ou:ld','across':':e k:o:s'}
FORM = dict(i=(320,2540,3130), I=(445,2040,2890), E=(605,1920,2650), A=(830,1760,2530),
 a=(880,1330,2760),o=(590,940,2670),u=(350,810,2290),e=(515,1510,2470),R=(465,1260,1640),
 m=(250,1060,2250),n=(295,1670,2530),l=(405,1150,2820),r=(385,1230,1550),w=(278,710,2270),y=(270,2540,3210))
MELODY=[(2,4,5,4,2,0),(4,2,3,1,0,-2),(0,2,4,2,1,0),(-2,0,2,3,4,5),
 (4,5,4,2,4,2),(0,2,1,4,2,0),(2,1,0,2,4,5)]

def syllable(code,f,dur,sr,rng,previous):
    onset,vowel,coda=(code+'::').split(':')[:3]
    t=np.arange(int(sr*dur))/sr
    x=t/dur
    # Glide into a sustained vowel, then close towards the ending consonant.
    start=onset[-1:] if onset[-1:] in FORM else vowel[0]
    end=coda[:1] if coda[:1] in FORM else vowel[-1]
    keys=[start,vowel[0],vowel[0],vowel[-1],end]
    times=[0,min(.28,.08/dur),.5,.83,1]
    if len(vowel)==3:
        keys.insert(3,vowel[1]);times.insert(3,.7)
    freq=f*2**((.10*np.sin(2*np.pi*5.3*t)*np.minimum(1,t*4)-.5*np.exp(-t*35))/12)
    freq+=(previous-f)*.45*np.exp(-t*46)
    phase=2*np.pi*np.cumsum(freq)/sr
    out=np.zeros_like(t)
    for j,(width,strength) in enumerate(((115,1),(150,.59),(195,.29))):
        center=np.interp(x,times,[FORM[k][j] for k in keys])
        for h in range(max(1,int((center.min()-width*3)/f)),int((center.max()+width*3)/f)+1):
            out+=strength*np.exp(-.5*((freq*h-center)/width)**2)*np.sin(phase*h)/h**.38
    out+=.34*np.sin(phase)+.09*np.sin(phase*2)
    out*=.4/(np.std(out)+.001)
    out*=np.interp(x,[0,.07,.2,.62,.82,1],[0,.79,1,.94,.75,0])
    if onset and onset[0] in 'sfh':
        out*=np.clip((t-.045)/.047,0,1)
    if onset and onset[-1] in 'nmlrw':
        out+=.16*np.sin(phase)*np.sin(np.pi*np.minimum(1,t/.08))
    for text,last in ((onset,False),(coda,True)):
        if not text:continue
        ch=text[-1] if last else text[0]
        if ch in FORM:continue
        length=min(.095 if ch in 'sfzhv' else .038,dur*.26)
        a=len(t)-int(length*sr) if last else 0
        n=int(length*sr)
        noise=rng.normal(size=n)
        hz=np.fft.rfftfreq(n,1/sr)
        hz0={'s':6500,'z':5200,'f':3850,'v':2250,'t':5100,'k':2700,'h':1610}.get(ch,1290)
        breath=np.fft.irfft(np.fft.rfft(noise)*np.exp(-.5*((hz-hz0)/1300)**2),n=n)
        out[a:a+n]+=breath*np.sin(np.linspace(0,np.pi,n))**2*(.87 if ch in 'sfthz' else .64)
    # Connect voiced consonants and soften the square edges of the sustained notes.
    if onset.startswith(('b','d','g','t','k','p')):
        out[:int(sr*.014)]*=.22
    return np.tanh(out)

def sing(index,beat,sr,tonic,scale,put):
    rng=np.random.default_rng(2513+index)
    previous=220.
    for block,line in enumerate([0,1,2,3,2,3,0,1,2,3]):
        words=LINES[index][line]
        phones=' '.join(WORDS[w] for w in words.lower().split()).split()
        offsets={4:[0,1.5,3,4.5],5:[0,1,2.5,3.5,5],6:[0,1,2,3,4.5,5.5]}[len(phones)]+[7.55]
        if block in (2,3,8,9):
            offsets={4:[0,1,2.5,4],5:[0,.75,1.5,3,4],6:[0,1,1.5,2.5,3.5,4]}[len(phones)]+[6.75]
        for j,code in enumerate(phones):
            at=8+8*block+offsets[j]
            degree=MELODY[index][j]+[0,-1,2,0][line]
            if j==len(phones)-1:degree=[2,1,4,0][line]
            midi=tonic+12*(degree//7)+scale[degree%7]
            if tonic>=62:midi-=12
            f=440*2**((midi-69)/12)
            dur=beat*(offsets[j+1]-offsets[j])*.99
            y=syllable(code,f,dur,sr,rng,previous)
            put(at,y*.52,0,True)
            if block in (2,3,8,9) and j>=2:
                harmony=syllable(code,f*1.498,dur,sr,rng,previous*1.498)
                put(at+.025,harmony*.115,.55)
            previous=f
