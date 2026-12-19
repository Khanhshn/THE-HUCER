"""Short original sound cues, mono in the game's effects channel."""
from pathlib import Path
import math, random, wave, struct
out=Path(__file__).resolve().parents[2]/'Assets/TheHucer/Scene03'
rate=44100
rng=random.Random(505)
for tag,duration in [('Burst',1.16),('Fright',1.66)]:
    data=bytearray();low=0
    for j in range(int(duration*rate)):
        t=j/rate
        noise=rng.uniform(-1,1)
        low+=.16*(noise-low)
        tone=lambda phase:math.sin(phase*math.tau)
        if tag=='Burst':
            v=0
            for start,gain in [(0,1),(.063,.59),(.188,.43),(.29,.22)]:
                a=t-start
                if a>=0:v+=gain*(.51*tone(64*a+1.7*(1-math.exp(-45*a)))*math.exp(-11*a)+low*math.exp(-8*a)+noise*.23*math.exp(-73*a)+.1*tone(753*a)*math.exp(-15*a))
        else:
            phase=415*t+137*t*t-107*t*t*t+1.6*tone(5*t)
            v=(.16*tone(phase)+.135*tone(phase*1.068)+.07*tone(phase*2.45)+.38*low+.11*noise)*math.exp(-1.75*t)+.46*tone(71*t+2.8*(1-math.exp(-17*t)))*math.exp(-4*t)
        v*=min(1,t*400,(duration-t)*11)
        data+=struct.pack('<h',int(23000*math.tanh(v)))
    with wave.open(str(out/(tag+'.wav')),'wb') as f:
        f.setparams((1,2,rate,0,'NONE',''));f.writeframes(data)
