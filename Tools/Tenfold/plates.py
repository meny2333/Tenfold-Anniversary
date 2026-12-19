"""Pack drawn plates and a separate rehearsal chart. No centerline loft or path generation."""
from pathlib import Path
import numpy as np, mapbox_earcut
from shapely.geometry import Polygon,LineString,box
from shapely.ops import unary_union
from shapely.validation import explain_validity

src=Path(__file__).parent
root=Path('Assets/Levels/Tenfold')
def place(points,folio):
    return np.array([list(map(float,s.split(','))) for s in points.split()])+16*folio
def fmt(points):
    return ' '.join(f'{x:g},{z:g}' for x,z in points)

plates={}; faces=[]
for line in (src/'Letter.map').read_text().splitlines():
    if line.startswith('#'):
        folio=int(line.split()[1]);faces.append(line);continue
    name,palette,cues,points=line.split(' | ')
    v=place(points,folio)
    p=Polygon(v)
    assert p.is_valid and p.exterior.is_ccw,(name,explain_validity(p))
    for n,q in plates.items():
        assert q.intersection(p).area<.00001,(n,name,q.intersection(p))
    plates[name]=p
    triangles=mapbox_earcut.triangulate_float64(v,np.array([len(v)],dtype=np.uint32))
    area=sum(Polygon(v[t]).area for t in triangles.reshape(-1,3))
    assert abs(area-p.area)<.00001,name
    faces.append(' | '.join([name,palette,cues,fmt(v),' '.join(map(str,triangles))]))

rehearsal=[place(l,i) for i,l in enumerate((src/'Turns.map').read_text().splitlines())]
turns=np.concatenate(rehearsal)
route=np.vstack([[0,0],turns,[290,286]])
for i,(dx,dz) in enumerate(np.diff(route,axis=0)):
    assert (dx==0 and dz>0) if i%2 else (dz==0 and dx>0)
# The only breaks in the ink are the three spans crossed in flight.
deck=unary_union(list(plates.values()))
spans=unary_union([box(76,74,78,75),box(104,101,105,102.5),box(146.5,144,149.5,145)])
assert deck.intersection(spans).area<.00001
margin=LineString(route+.5).buffer(.31).difference(deck.union(spans))
assert margin.area<.00001,str(margin)[:600]
(root/'Landscape.txt').write_text('\n'.join(faces)+'\n')
(root/'Pearls.txt').write_text('\n'.join(map(fmt,rehearsal))+'\n')
(root/'Bends.txt').write_text(' '.join(map(str,turns.sum(axis=1).astype(int)))+'\n')
print(f'{len(plates)} plates / {len(turns)} turns, margin >=0.93m')
