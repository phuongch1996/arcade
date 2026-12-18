"""Import ordinary Classic levels. Run from the Pocket Arcade project root."""
import csv, json, re, sys
from pathlib import Path

root = Path(sys.argv[1] if len(sys.argv)>1 else 'D:/SourceCode/arrow') / 'Assets/Resources/Circuit'
def levels(file):
    return json.loads(file.read_text(encoding='utf-8-sig'))['levels']
patches = {p['index']:p for p in levels(root/'ClassicBlockingLayouts.json')}

def convert(index, level):
    # Reserve the Freeze / Key-Lock tutorial slots even in packs without their flags.
    if index+1 in (7,11): return
    if (level.get('category') or level.get('followDiagonalPaths') or level.get('keepBoardOrientation')
        or not re.fullmatch(r'[0-9a-f]+\.bytes',level.get('source','0.bytes'))
        or any(a.get('special') or a.get('param') or 'inkRgb' in a or 'color' in a for a in level['arrows'])):
        return
    patch = patches.get(index,{})
    lines = [a['points'][:] for a in level['arrows']]
    for i in patch.get('reversed',[]): lines[i].reverse()
    for edit in patch.get('patches',[]): lines[edit['arrow']] = edit['points']
    w,h = level['width'],level['height']
    if w>h:
        lines = [[(p%w)*h + h-1-p//w for p in line] for line in lines]
        w,h = h,w
    if w>29 or h>43: return
    paths, occupied = [], {}
    bends = 0
    for i,line in enumerate(lines):
        if i in patch.get('removed',[]): continue
        cells = line[:1]
        for a,b in zip(line,line[1:]):
            if a==b or (a%w!=b%w and a//w!=b//w): return
            step = (1 if a//w==b//w else w) * (1 if a<b else -1)
            cells.extend(range(a+step,b+step,step))
        if len(cells)<2:return
        for p in cells:
            if p in occupied or not 0<=p<w*h:return
            occupied[p]=len(paths)
        bends+=sum(a-b!=b-c for a,b,c in zip(cells,cells[1:],cells[2:]))
        paths.append(cells)
    n=len(paths)
    if n<3 or len(occupied)<.72*w*h:return
    deps=[]
    for i,cells in enumerate(paths):
        head=cells[0]
        step=head-cells[1]
        blockers=set()
        p=head+step
        while 0<=p<w*h and (abs(step)==w or p//w==head//w):
            if p in occupied:
                if occupied[p]==i:return
                blockers.add(occupied[p])
            p+=step
        deps.append(blockers)
    depth=0
    remaining=set(range(n))
    while remaining:
        free={i for i in remaining if deps[i].isdisjoint(remaining)}
        if not free:return
        if depth==0:opening=len(free)
        remaining-=free
        depth+=1
    edges=sum(map(len,deps))
    rating=round(n+depth*2+edges*.24+bends*.09+15*(1-opening/n),3)
    data=dict(source=index+1,width=w,height=h,paths=[dict(cells=p) for p in paths])
    return data,(rating,n,depth,edges,bends,opening),tuple(sorted(tuple(p) for p in paths))

pool={}
for i,level in enumerate(l for f in sorted((root/'LevelSet0').glob('*.json')) for l in levels(f)):
    result=convert(i,level)
    if result:
        data,metrics,key=result
        pool.setdefault((data['width'],data['height'],key),(data,metrics))
print('eligible',len(pool))
assert len(pool)>=1000
# Prioritize comfortable touch targets, then sort by dependency complexity.
chosen=sorted(pool.values(),key=lambda item:max(item[0]['width']/620,item[0]['height']/840))[:1000]
chosen.sort(key=lambda x:x[1])
with open('Docs/ArrowEscape.csv','w',newline='') as f:
    log=csv.writer(f)
    log.writerow('difficulty,stage,classic,width,height,rating,arrows,depth,blockers,bends,opening'.split(','))
    for name,start,end in [('Easy',0,334),('Medium',334,667),('Hard',667,1000)]:
        group=chosen[start:end]
        print(name,group[0][1],group[-1][1],max(d['width'] for d,m in group),max(d['height'] for d,m in group))
        for stage,(d,m) in enumerate(group,1):
            log.writerow([name,stage,d['source'],d['width'],d['height'],*m])
        Path('Assets/Resources/ArcadeLevels/Arrow'+name+'.json').write_text(json.dumps({'boards':[d for d,m in group]},separators=(',',':')))
