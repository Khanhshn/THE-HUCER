"""Generate the room's short foley and message sounds. Optional argument: Unity root."""
from pathlib import Path
import sys, math, wave, struct, random
out=Path(sys.argv[1] if len(sys.argv)>1 else Path(__file__).resolve().parents[2])/'Assets/TheHucer/Scene05'
rng=random.Random(1111)
for tag,duration in [('Key',.087),('Off',.42),('Send',.18),('Receive',.42),('Step',.15)]:
    data=bytearray()
    low=0
    for j in range(int(44100*duration)):
        t=j/44100
        noise=rng.uniform(-1,1)
        low+=.13*(noise-low)
        waveAt=lambda f:math.sin(math.tau*t*f)
        if tag=='Key': v=(noise*.32+waveAt(720)*.2+low)*math.exp(-83*t)+.36*noise*math.exp(-135*abs(t-.042))
        if tag=='Off': v=.35*waveAt(465-391*t)*math.exp(-8*t)+noise*math.exp(-110*t)
        if tag=='Send': v=.38*waveAt(396+1400*t)*math.exp(-14*t)
        if tag=='Receive': v=.29*waveAt(988)*math.exp(-12*t)+.33*waveAt(1318)*math.exp(-21*abs(t-.105))
        if tag=='Step': v=(1.25*low+.59*waveAt(130-382*t))*math.exp(-26*t)
        data+=struct.pack('<h',int(28000*math.tanh(v)*min(1,t*700,(duration-t)*60)))
    with wave.open(str(out/(tag+'.wav')),'wb') as f:
        f.setparams((1,2,44100,0,'NONE',''));f.writeframes(data)
