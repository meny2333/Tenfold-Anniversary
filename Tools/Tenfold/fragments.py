"""Project selected annotation bounds into the level's local landscape coordinates.
Only needed to reselect motifs. The editor uses the checked-in text, with no Haru dependency.
"""
import json
from pathlib import Path

catalog = json.loads(Path('../haru/tools/scene_annotations/data/catalog.json').read_text())['levels']
lines = ['# motif x y z width height depth source-slot/entry/fileID']

def take(level, entry, motif, bounds, origin, anchor, sx, sz, scale, offsets=None):
    objects = catalog[level]['entries'][entry]['objects']
    for item in objects[slice(*bounds)]:
        b = item['worldBounds']
        p, s = b['center'], b['size']
        name = item['name']
        label = motif(name) if callable(motif) else motif
        dx, dz = (offsets or {}).get(int(item['localFileId']), (0,0))
        pos = (anchor[0]+(p['x']-origin[0])*sx+dx, anchor[1], anchor[2]+(p['z']-origin[1])*sz+dz)
        size = [s[k]*scale for k in 'xyz']
        coords = ' '.join(f'{a:.3f}' for a in [*pos,*size])
        lines.append(f"{label} {coords} {level}/{entry}/{item['localFileId']}")

# Split the opening stagger into a shelf and a broken cornice.
take(45,1,'snow',(0,15),(5,10),(-10,-1,10),-.92,.91,.87)
take(45,2,'bare',(0,1),(-5,7),(-7,-.5,8),1,1,.89)
take(7,5,'maple',(0,9),(0,46),(-6,-1,64),.62,.31,.55,{1048:(-4.5,0)})
take(7,5,'maple',(17,25),(-52,485),(16,-1,74),-.51,.38,.38)
take(6,1,'spire',(3,7),(15,258),(16,-7,144),.57,1.13,.57)
take(58,4,'pavilion',(0,1),(6,114),(-7,-1.6,220),1,1,.48)
lotus = lambda n: 'pollen' if n.startswith('flower') else 'leaf'
take(58,40,lotus,(0,14),(17,571),(15,-1.94,241),1.02,1.14,.78)
take(58,40,lotus,(14,33),(-10,567),(-5,-1.94,229),.89,1,.83)
take(58,40,lotus,(33,57),(-11,600),(-6,-1.94,260),1,.84,.79)
take(30,5,'helium',(0,1),(65,229),(-5,2,297),1,1,1.36)
take(30,5,'helium',(2,4),(35,460),(14,1,310),1,.18,1.12)
take(16,4,'city',(0,10),(56,750),(4,-22,32),.52,.47,.39)
take(32,14,'hanging',(2,10),(-22,674),(-8,3.8,614),1.04,.61,.52)
# Place the small flotillas in the channels around the jetty, door and circular quay.
west = {2288:(-4,1), 2441:(4,0), 1567:(7,-1), 428:(-4,1), 2673:(3,0),
        1336:(-10,1), 1660:(-6.4,2), 102:(-10,5), 1618:(-10,5), 983:(-10,1.6), 1669:(-12,-4)}
east = {1607:(-.8,0), 2013:(11,-20), 727:(9,-20), 2328:(2,-36), 1536:(4,-32)}
take(32,16,'lantern',(1,19),(-19,750),(-15,-1.84,638),.92,.87,.58,west)
take(32,16,'lantern',(19,22),(-29,690),(-17,-1.84,604.5),1,.86,.66,{126:(0,-2)})
take(32,16,'lantern',(22,32),(-22,750),(.7,-1.84,629),.98,.92,.68,east)
Path('Assets/Levels/Tenfold/Fragments.txt').write_text('\n'.join(lines)+'\n')
print(len(lines)-1, 'references')
