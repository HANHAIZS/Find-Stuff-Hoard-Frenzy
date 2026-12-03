import json,zipfile,io,re,math,hashlib
from pathlib import Path
root=Path('/Users/zhangshuai/Clutter Hunt');out=Path('/private/tmp/placement-audit-20261128')
z=zipfile.ZipFile('/Users/zhangshuai/Library/Containers/com.tencent.xinWeChat/Data/Documents/xwechat_files/wxid_j6wwphs9xfw222_5b50/msg/file/2026-11/寻物_新三关_Unity交付_20261127.zip');a=zipfile.ZipFile(io.BytesIO(z.read(next(n for n in z.namelist()if n.endswith('_Assets.zip')))));prefix='Assets/JunkSearchThreeLevels/'
manifest=json.loads((out/'manifest.json').read_text());art={i['id']:i for i in manifest['items']};errors=[];rows=[];overrides=[]
def near(x,y):return abs(x-y)<max(1e-5,abs(y)*1e-6)
def vec(block,key):
 m=re.search(r'^  '+key+r':\n((?:    [xyzw]: [^\n]+\n)+)',block,re.M)
 return {k:float(v)for k,v in re.findall(r'    ([xyzw]): ([^\n]+)',m[1])}
def ref(block,key):return int(re.search(r'^  '+key+r':\n    fileID: (\d+)',block,re.M)[1])
def check(ok,msg):
 if not ok:errors.append(msg)
for n in range(1,4):
 src=json.loads((out/f'source{n}.json').read_text());cur=json.loads((out/f'current{n}.json').read_text());check(len(src['items'])==len(cur['placements']),f'L{n} count')
 # Independent read of original native prefab (never imported or executed).
 text=a.read(prefix+f'Prefabs/Levels/Level_{n:02}.prefab').decode().replace('\r\n','\n');spl=re.split(r'^--- !u!(\d+) &(\d+)\n',text,flags=re.M);blocks={int(spl[i+1]):(int(spl[i]),spl[i+2])for i in range(1,len(spl),3)}
 names={k:re.search(r'^  m_Name: (.*)$',b,re.M)[1]for k,(t,b)in blocks.items()if t==1};trans={k:b for k,(t,b)in blocks.items()if t==4};go_trans={ref(b,'m_GameObject'):k for k,b in trans.items()}
 itemroots={int(m[1]):go_trans[go]for go,name in names.items()if(m:=re.match(r'^(\d{3})__',name))}
 renderers={}
 for k,(t,b)in blocks.items():
  if t!=212:continue
  tr=go_trans[ref(b,'m_GameObject')];chain=[]
  while tr in trans:
   chain.append(tr);name=names[ref(trans[tr],'m_GameObject')];m=re.match(r'^(\d{3})__',name)
   if m:renderers[int(m[1])]=(b,chain);break
   tr=ref(trans[tr],'m_Father')
 sprites={}
 for line in (out/f'sprites{n}.txt').read_text().splitlines():
  ident,w,h,px,py,path=line.split('|');sprites[ident]=(float(w),float(h),float(px),float(py),path)
 check(len(itemroots)==len(src['items'])==len(renderers),f'L{n} prefab count')
 for i,(s,c)in enumerate(zip(src['items'],cur['placements'])):
  tag=f'L{n} item{i} {s["id"]}';shape=cur['shapes'][c['shape']];factor=.22 if n==1 and i in(17,36)else .25 if(n==1 and i==40)or(n==2 and i in(71,73))else 1
  check(shape['sprite']==s['id'],tag+' sprite');check(shape['category']==s['storageType'],tag+' category')
  for key,k in [('position','x'),('position','y')]:check(near(c[key][k],s[k]),tag+' '+key+k)
  check(near(c['angle'],s['angle']),tag+' angle')
  for axis in('x','y'):check(near(c['scale'][axis],s['scale'+axis.upper()]*factor),tag+' scale'+axis)
  check(len(shape['outline'])==len(art[s['id']]['colliderPoints'])and all(near(v[k],w[k])for v,w in zip(shape['outline'],art[s['id']]['colliderPoints'])for k in('x','y')),tag+' polygon')
  if factor!=1:overrides.append({'level':n,'index0':i,'sprite':s['id'],'name':art[s['id']]['name'],'factor':factor})
  b=trans[itemroots[i]];pos=vec(b,'m_LocalPosition');scale=vec(b,'m_LocalScale');rot=vec(b,'m_LocalRotation')
  check(near(pos['x']*100,s['x'])and near(pos['y']*100,s['y']),tag+' source prefab position')
  check(near(scale['x'],s['scaleX'])and near(scale['y'],s['scaleY']),tag+' source prefab scale')
  check(near(rot['z'],math.sin(math.radians(s['angle'])/2))and near(rot['w'],math.cos(math.radians(s['angle'])/2)),tag+' source prefab rotation')
  rb,chain=renderers[i];check(int(re.search(r'^  m_SortingOrder: (-?\d+)',rb,re.M)[1])==i==s['sortingOrder'],tag+' sorting')
  check(re.search(r'^  m_FlipX: (\d)',rb,re.M)[1]=='0' and re.search(r'^  m_FlipY: (\d)',rb,re.M)[1]=='0',tag+' separate flip flags')
  guid=re.search(r'^  m_Sprite:\n    fileID: \d+\n    guid: (\w+)',rb,re.M)[1];meta=a.read(prefix+'Art/Items/'+s['id']+'.png.meta').decode();check(guid==re.search(r'^guid: (\w+)',meta,re.M)[1],tag+' source sprite GUID')
  for tr in chain[:-1]:
   tb=trans[tr];vp=vec(tb,'m_LocalPosition');vs=vec(tb,'m_LocalScale');vr=vec(tb,'m_LocalRotation');check(all(near(vp[k],0)for k in'xyz')and near(vr['z'],0)and near(vr['w'],1),tag+' inner transform position/rotation')
  w,h,px,py,path=sprites[s['id']];ar=art[s['id']];check(w==ar['width']and h==ar['height']and near(px,w*.5)and near(py,h*.5),tag+' imported sprite dimensions/pivot')
  check(hashlib.sha256((root/path).read_bytes()).hexdigest()==ar['sha256'],tag+' PNG pixels')
 bggo=next(k for k,name in names.items()if name=='Background');bs=vec(trans[go_trans[bggo]],'m_LocalScale');check(near(bs['x'],src['backgroundScale'])and near(bs['y'],src['backgroundScale'])and near(cur['backgroundScale'],src['backgroundScale']),f'L{n} background scale')
 check((root/'Assets/Art/DesignImports/ThreeLevels/Data/Levels'/f'Level_{n:02}.json').read_bytes()==a.read(prefix+f'Data/Levels/Level_{n:02}.json'),f'L{n} unchanged source JSON')
 rows.append({'level':n,'items':len(src['items']),'mirrors':sum(i['scaleX']<0 or i['scaleY']<0 for i in src['items']),'nonuniform':sum(not near(abs(i['scaleX']),abs(i['scaleY']))for i in src['items']),'backgroundId':src['backgroundId'],'backgroundScale':src['backgroundScale']})
report={'levels':rows,'approvedOverrides':overrides,'unexpectedDifferences':errors,'basis':'Original delivery zip JSON + original native prefabs + original PNG/meta, compared independently to current decrypted definitions and imported native Sprite readback'}
(out/'audit.json').write_text(json.dumps(report,ensure_ascii=False,indent=2));print(json.dumps(report,ensure_ascii=False,indent=2))
