"""Tenfold • Returning Current. Run from project root: python Tools/Tenfold/score.py FluidR3_GM.sf2
Requires mido, fluidsynth and ffmpeg. One score unit = eighth note, 96 BPM.
"""
from pathlib import Path
import random, subprocess, sys, tempfile
import mido

out=Path('Assets/Levels/Tenfold')
score=mido.MidiFile(ticks_per_beat=960)
clock=score.add_track('Returning Current')
clock.append(mido.MetaMessage('set_tempo',tempo=625000))
# Register, placement and room send for each player.
players=[('Grand',0,63,110,39),('Harp',46,37,92,44),('Cello',42,50,73,47),
         ('Bowed choir',48,78,80,46),('Bass',33,64,98,10),('Nylon',24,87,97,26),
         ('Vibes',11,79,80,51),('Flute',73,72,67,48),('Pizz',45,34,88,29),
         ('Kit',0,64,90,15),('Felt',4,49,71,36)]
events=[[] for p in players]
rng=random.Random(1212)

def event(ch,t,typ,**kw):
    events[ch].append((max(0,round(480*t)),mido.Message(typ,channel=ch,**kw)))

def play(ch,t,key,length,vel):
    event(ch,t,'note_on',note=key,velocity=vel+rng.randint(-3,3))
    event(ch,t+length,'note_off',note=key,velocity=0)

def expression(ch,times):
    for (a,x),(b,y) in zip(times,times[1:]):
        for i in range((b-a)*4):
            event(ch,a+i/4,'control_change',control=11,value=round(x+(y-x)*i/(4*(b-a))))

expression(3,[(0,42),(32,74),(60,105),(64,66),(92,110),(96,81),(122,115),(130,40),
              (155,80),(162,57),(189,112),(192,74),(218,102),(224,72),(246,116),
              (253,63),(260,119),(281,124),(292,44),(315,91),(329,16)])
# D major, descending inner voices, borrowed iv at the end of the dive.
chords='D F G A D F E A B F G D E F G A B A G M D F G A B G D A E F G S G A F B G A D D'.split()
voicings={'D':[38,50,57,62,66,76], 'F':[42,49,57,61,66,69],
          'G':[31,50,55,59,66,69], 'A':[33,52,57,61,64,71],
          'B':[35,47,54,57,62,73], 'E':[40,52,55,59,62,66],
          'M':[31,50,55,58,64,70], 'S':[33,52,57,62,64,69]}
# Pitches and lengths are written independently of the chart. 0 = breath.
melody=[
'69:4 74:4 73:4 69:3 0:1 71:2 69:2 66:4 64:4 61:2 64:2',
'69:3 74:1 76:5 0:1 73:2 69:2 66:2 67:4 71:3 69:1 64:4 0:2 64:1 66:1',
'71:4 74:2 76:2 78:4 76:2 73:2 74:3 71:3 69:2 66:5 0:1 64:2',
'67:2 71:2 74:3 76:1 73:5 69:3 71:2 74:2 78:4 76:6 0:2',
'78:4 76:4 73:4 69:4 71:6 69:2 70:6 0:2',
'69:4 74:2 76:4 78:2 73:4 71:4 74:6 73:2 76:2 81:2',
'83:6 81:2 78:4 74:2 71:2 69:5 66:1 69:2 73:4 0:2 76:2',
'79:4 78:2 76:2 73:5 69:1 73:2 74:3 78:1 81:4 76:5 0:1 76:2',
'81:4 86:4 85:3 81:1 76:4 78:6 76:2 74:4 71:2 69:2',
'69:4 74:4 73:4 69:4 66:2 64:2 62:7 0:5']
attacks=set()
for part,phrase in enumerate(melody):
    t=part*32
    for token in phrase.split():
        note,dur=map(int,token.split(':'))
        if note:
            attacks.add(t)
            vel=[79,85,94,91,73,86,99,97,107,77][part]+(6 if t%8==0 else -3)
            ch=7 if part==4 else 0
            play(ch,t,note,dur*(.93 if dur>1 else .75),vel)
            if part in (6,7,8) and dur>=3:
                play(0,t+.018,note-12,dur*.79,vel-18)
            if part in (0,2,5,8) and dur>=4:
                play(6,t+.028,note,2.8,vel-25)
        t+=dur
    assert t==(part+1)*32,(part,t)

for bar,name in enumerate(chords):
    t=bar*8
    root,low,a,b,c,d=v=voicings[name]
    part=bar//4
    energy=[0,1,2,2,0,1,3,3,4,0][part]
    if bar<4 or 36<=bar<39:
        # Rolled left hand, leaving the suspended top voice alone.
        for i,j in enumerate([0,1,2,3]):
            play(0,t+i*.057,v[j],6.6-i*.3,68-i*5)
        if bar in (1,2,37):play(1,t+6,a,1.8,62)
    elif bar<39:
        play(4 if energy else 10,t,root,4.2 if energy else 7.7,74+energy*5)
        if energy:
            play(4,t+5,root+7,1.32,65+energy*4)
            if bar%2:play(4,t+7,root+12,.81,66)
        if bar in (4,8,12,20,24,28,32):play(9,t,49,2,42+energy*6)
    if 2<=bar<39:
        for key in (a,b,c):play(3,t-.12,key,7.99,55+energy*6)
    if 4<=bar<36:
        pattern=[[1,3,4,5,4,3,2,3],[1,2,4,3,5,4,3,2],[2,3,4,2,3,4,5,4]][bar%3]
        for i,j in enumerate(pattern):
            if not energy and i not in (0,3,6):continue
            if energy==1 and i in (2,5):continue
            play(1 if bar<20 or bar>=32 else 5,t+i+rng.uniform(0,.036),v[j],1.37,51+energy*4+(i%3==0)*8)
    if 8<=bar<16 or 24<=bar<36:
        for i in [1,3,6.5]:
            for k,key in enumerate([a,b,c]):play(5 if bar<16 or bar>=32 else 10,t+i+k*.027,key,.53,51+energy*3)
    if energy and bar!=31:
        for i in ([0,4.5] if energy<3 else [0,3.5,5] if bar%2 else [0,3,4.5,7]):
            play(9,t+i,36,.4,63+energy*9)
        for i in [2,6]:play(9,t+i+.023,37 if energy<3 else 38,.45,56+energy*9)
        for i in range(8):
            if energy<2 and not i%2:continue
            play(9,t+i+.036*(i%2),46 if i==7 and bar%2 else 42,.36,30+energy*4+(i%2)*14)
        if bar in (15,23,27,35):
            for i,key in enumerate([50,47,45,43]):play(9,t+6+i*.5,key,.3,65+i*7)
# A second, slower line under the dive, answered above the surf.
for start,ch,notes in [(128,2,[47,54,57,61,59,54,52,50,55,58,62,64]),
                       (256,7,[71,74,78,76,73,69,73,76,78,81,78,74])]:
    t=start
    for key,length in zip(notes,[4,2,2,4,2,2,3,3,2,4,2,2]):
        play(ch,t,key,length*.96,74);t+=length
# Each turn has a real attack, even where the long line crosses the beat.
turns=list(map(int,(out/'Bends.txt').read_text().split()))
for t in turns:
    if t not in attacks:
        v=voicings[chords[t//8]]
        play(6 if 128<=t<160 or t<32 else 8,t,v[[1,4,3,2,4,2,3,4][t%8]],.83,85 if t%2==0 else 77)
for i,n in enumerate([38,50,57,64,66,69,74,81]):play(0,320+i*.102,n,8,81-i*4)
play(6,320.76,86,7,51)
for ch,(name,program,pan,level,room) in enumerate(players):
    track=score.add_track(name)
    track.append(mido.Message('program_change',channel=ch,program=program))
    for cc,value in [(7,level),(10,pan),(91,room)]:
        track.append(mido.Message('control_change',channel=ch,control=cc,value=value))
    prev=0
    for tick,msg in sorted(events[ch],key=lambda pair:pair[0]):
        track.append(msg.copy(time=tick-prev));prev=tick
score.save('Tools/Tenfold/ReturningCurrent.mid')
with tempfile.TemporaryDirectory() as tmp:
    wav=tmp+'/mix.wav'
    subprocess.run(['fluidsynth','-ni','-g','.52','-r','48000','-O','float','-F',wav,sys.argv[1],'Tools/Tenfold/ReturningCurrent.mid'],check=True)
    subprocess.run(['ffmpeg','-loglevel','error','-y','-i',wav,'-af','highpass=f=32,acompressor=threshold=0.12:ratio=2:attack=22:release=190:makeup=2,volume=2dB,alimiter=limit=0.83:level=false:latency=true,afade=t=out:st=102:d=2','-t','104','-c:a','libvorbis','-q:a','7','-metadata','title=Returning Current',str(out/'Postmarked.ogg')],check=True)
