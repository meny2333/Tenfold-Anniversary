#!/usr/bin/env python3
"""Apply source-frame observations to the preserved first playable chart.
Usage: python3 refine_chart.py --baseline /path/chart.before.json --evidence-dir /path/evidence
Frame numbers are zero-based at 30 fps. All output chart times are reference/audio seconds.
"""
import argparse,csv,json
from pathlib import Path
from fold_observations import fold_observations
p=argparse.ArgumentParser();p.add_argument('--baseline',type=Path,required=True);p.add_argument('--evidence-dir',type=Path,required=True);args=p.parse_args()
root=Path(__file__).resolve().parents[2]
data=root/'Assets/Levels/BV1o4sB6vE77/Data';chart=json.loads(args.baseline.read_text());old=chart['turns']
priority=json.loads((data/'priority-window-observations.json').read_text())
boundary_review=dict(priority['foldBoundaryReview'],evidenceDirectory=priority['evidenceDirectory'],sourceManifest=priority['sourceManifest'])
spatial=fold_observations(args.evidence_dir,boundary_review)
fold_clear=[e['sourceFrame'] for e in spatial['events'] if e['evidenceStatus']=='observed']
gold83=json.loads((data/'gold-83-observations.json').read_text())
gold83_clear=[e['representativeFrame'] for e in gold83['events'] if e['status']=='observed']
# Each extremum is visually checked on preceding and following frame; exception f332 follows a 12-frame segment.
observed_groups=[
 ('opening',269,399,[272,278,284,290,296,302,308,314,320,332,338,344,350,356,362,368,374,380,386,392,398],'early-head.csv','early-full'),
 ('red-14',420,433,[422,428],'intro-head.csv','intro-clear1.jpg'),
 ('red-15',454,469,[458,464],'intro-head.csv','intro-clear2.jpg'),
 ('red-16',493,505,[494,500],'intro-head.csv','intro-clear4.jpg'),
 ('red-17',526,541,[530,536],'intro-head.csv','intro-clear5.jpg'),
 ('fold-23',685,812,fold_clear,'continuous source frames f675-812; two flare-obscured corners kept separately with timing ranges','fold-turncheck1.jpg;fold-turncheck2.jpg;fold-turncheck3.jpg;fold-turncheck4.jpg'),
 ('blue-36',1093,1171,[1094,1100,1109,1114,1118,1127,1132,1136,1145,1150,1154,1163,1167],'manual front-cap tracking; generic blue-core detector rejected where bloom selected another edge','blue-clear1.jpg;blue-clear2.jpg;blue-clear3.jpg;blue-clear4.jpg;blue-clear5.jpg;blue-mid1.jpg;blue-mid2.jpg;blue-mid3.jpg'),
 ('gold-79',2380,2487,[2384,2390,2396,2402,2408,2414,2420,2426,2432,2438,2444,2450,2456,2462,2468,2474,2480,2486],'gold-core.csv + manual front-cap check across glow flashes; extrema may plateau for 2 frames','gold-clear1.jpg;gold-clear2.jpg;gold-clear3.jpg;gold-clear4.jpg;gold-clear5.jpg;gold-clear6.jpg;gold-clear7.jpg'),
 ('gold-83',2488,2521,gold83_clear,'Reviewed continuous 34-frame window; six direction changes, three flare-bracketed; f2498 is straight travel','gold-83-observations.json -> turn-triplets-1.jpg;turn-triplets-2.jpg'),
]
for e in priority['events']:
 observed_groups.append((e['id'],*e['sourceFrameRange'],[e['sourceFrame']] if e['evidenceStatus']=='observed' else [],e['basis'],'priority-window-observations.json -> '+e['evidenceSheet']))
heads=[f for _,_,_,frames,_,_ in observed_groups for f in frames]
windows=[
 ('W100',3015,3036,'straight-100','Continuous first-person line toward concentric gate; no line elbow'),
 ('W104',3111,3132,'straight-104','Continuous first-person line toward concentric gate; no line elbow'),
 ('W107',3207,3228,'straight-107','Continuous first-person line toward concentric gate; no line elbow'),
 ('W111',3309,3363,'straight-111','Central line stays straight; curved side ribbons are separate'),
 ('W114',3399,3420,'straight-114','Continuous first-person line toward concentric gate; no line elbow'),
 ('W117',3495,3516,'straight-117','Continuous first-person line toward concentric gate; no line elbow'),
 ('HUD-tail',4574,4752,'tail-continuous1','HUD/cinematic tail after polarity switch; old final-maze taps have no player-front reversal evidence. The outgoing loop recedes through f4608; subsequent rhombi are closed HUD outlines, not an advancing player trail'),
]
for measured in priority['straightWindows']:
 i=next(i for i,w in enumerate(windows) if w[0]==measured['id'])
 windows[i]=(measured['id'],*measured['sourceFrameRange'],str(Path(priority['evidenceDirectory'])/Path(measured['evidenceSheets'][0]).stem),measured['basis'])
changes=[];out=[]
for i,t in enumerate(old,1):
 sec=t['time'];reason=None;fr=[]
 for name,a,b,frames,measurement,sheet in observed_groups:
  if a/30<=sec<=b/30:reason=name+': replace beat-density guess with continuously observed line-head extrema';fr=[a,b]
 for name,a,b,sheet,desc in windows:
  if a/30<=sec<=b/30:reason=name+': '+desc;fr=[a,b]
 if sec>=158.266666:reason='Source collapses at f4749; faint residual light at f4752; first black frame f4753; no final visible turn';fr=[4746,4749,4752,4753]
 if reason:changes.append({'action':'remove','oldIndex':i,'oldTime':sec,'sourceFrames':fr,'basis':reason});continue
 nt=dict(t);nt['evidenceStatus']='inferred-unverified';nt['note']='UNVERIFIED retained playable fallback; old turn timing was beat-density inference.'
 nt['legacySection']=t.get('note','').split('|')[0].strip()
 out.append(nt)
for f in heads:
 sec=round(f/30,6)
 out.append({'time':sec,'note':f'Observed moving white line-head reversal at source f{f}; before/after f{f-1}/f{f+1}; timing uncertainty 1 source frame.','evidenceStatus':'observed','sourceFrame':f,'sourceFrameRange':[f-1,f+1],'uncertaintySec':0.033333})
 changes.append({'action':'add','newTime':sec,'sourceFrames':[f-1,f,f+1],'basis':'Observed front face changes travel direction; white line-body is the player trail, wireframe is future path'})
extra_events=[dict(e,observationField='spatialObservationId',observationId=e['id'],observationFile='route-spatial-observations.json') for e in spatial['events']]
extra_events += [dict(e,sourceFrame=e['representativeFrame'],evidenceStatus=e['status'],observationField='observationId',observationId='gold-83-f'+str(e['representativeFrame']),observationFile='gold-83-observations.json') for e in gold83['events']]
extra_events += [dict(e,observationField='observationId',observationId=e['id'],observationFile='priority-window-observations.json') for e in priority['events']]
for e in extra_events:
 if e['evidenceStatus']=='observed':
  nt=next(t for t in out if t.get('sourceFrame')==e['sourceFrame'])
 else:
  nt={'time':e['referenceTime'],'sourceFrame':e['sourceFrame'],'evidenceStatus':e['evidenceStatus']}
  out.append(nt)
  changes.append({'action':'add','newTime':nt['time'],'sourceFrames':e['sourceFrameRange'],'basis':e['basis']})
 nt.update({'sourceFrameRange':e['sourceFrameRange'],e['observationField']:e['observationId'],
            'sourceTimeRange':[round(f/30,6) for f in (e['sourceFrameRange'][0],e['sourceFrameRange'][-1])],
            'uncertaintySec':round(max(abs(e['sourceFrame']-f) for f in e['sourceFrameRange'])/30,6),
            'note':e['basis']+' Reference time is the corner arrival estimate; see '+e['observationFile']+' for evidence.'})
 if 'partialBloomFrameRange' in e:nt['partialBloomFrameRange']=e['partialBloomFrameRange']
 for c in changes:
  if c['action']=='add' and c.get('newTime')==nt['time']:
   c['sourceFrames']=e['sourceFrameRange'];c['basis']=e['basis']
out.sort(key=lambda x:x['time'])
chart.update({'timeDomain':'reference-audio','referenceOffsetSec':0.0,'musicDelaySec':0.0,'turns':out,'endTime':158.4,'endTimeMeaning':'Existing completion behavior retained at reference/audio 158.4s (f4752 still has faint residual light); first black source frame is f4753 (158.433333s). Media/audio continues to 161.007166s. Reference offset is zero; this level isolates user MusicDelay preferences.','reconstructionStatus':'partial-observation-replacement','observedTurnCount':len(heads)})
changes.append({'action':'endTime','oldTime':159.0,'newTime':158.4,'sourceFrames':[4746,4749,4752,4753],'basis':'Retain existing 158.4 completion behavior; f4752 residual glow, first black f4753; no input turn or audio trim'})
chart['occludedTimingTurnCount']=sum(t['evidenceStatus']=='observed-occluded-timing' for t in out)
assert all(a['time']<b['time'] for a,b in zip(out,out[1:]));assert 0<out[0]['time']<out[-1]['time']<chart['endTime']
(data/'chart.json').write_text(json.dumps(chart,ensure_ascii=False,indent=1)+'\n')
(data/'route-spatial-observations.json').write_text(json.dumps(spatial,ensure_ascii=False,indent=2)+'\n')
(data/'chart-observations.json').write_text(json.dumps({'timeDomain':'reference-audio','referenceOffsetSec':0,'fps':30,'zeroBasedFrames':True,'evidenceDirectory':str(args.evidence_dir),'lineHeadTracking':{'turnFrames':heads,'groups':[{'id':name,'frameWindow':[a,b],'turnFrames':frames,'measurement':measurement,'evidenceSheet':sheet} for name,a,b,frames,measurement,sheet in observed_groups]},'noTurnWindows':[{'id':name,'startFrame':a,'endFrame':b,'startTime':a/30,'endTime':b/30,'evidenceSheet':sheet+'.jpg','basis':desc} for name,a,b,sheet,desc in windows],'tailMapping':{'startFrame':4574,'startTime':4574/30,'outgoingLoopVisibleThroughFrame':4608,'hudThroughFrame':4748,'collapseFrame':4749,'residualGlowFrame':4752,'blackFrame':4753,'evidenceSheets':['tail-cut-detail.jpg','tail-continuous1.jpg','tail-continuous2.jpg','tail-continuous3.jpg'],'boundaryReview':dict(priority['tailBoundaryReview'],evidenceDirectory=priority['evidenceDirectory']),'sampling':'Tail cut f4570-4581 at 30fps; whole tail f4572-4752 at 10fps; exact-n boundary f4750-4754 at 30fps','meaning':'No input turns are mapped to the HUD tail; endTime still holds full visual playback.'},'additionalEvidenceIndices':['gold-83-observations.json','route-spatial-observations.json','priority-window-observations.json'],'changes':changes,'unverifiedPolicy':'Other old turns retained as explicit inferred-unverified pending visual tracking; do not claim full route restoration.'},ensure_ascii=False,indent=2)+'\n')
with (data/'chart-changes.csv').open('w') as h:
 w=csv.writer(h);w.writerow(['action','old_time','new_time','source_frames','basis'])
 for c in changes:w.writerow([c['action'],c.get('oldTime',''),c.get('newTime',''),';'.join(map(str,c['sourceFrames'])),c['basis']])
print(json.dumps({'oldCount':len(old),'newCount':len(out),'observed':len(heads),'removed':sum(c['action']=='remove' for c in changes),'endTime':chart['endTime'],'timeDomain':chart['timeDomain']},indent=2))
