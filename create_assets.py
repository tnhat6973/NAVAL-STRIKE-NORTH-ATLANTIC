from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import zoom, gaussian_filter, sobel
import os, math, wave, shutil

ROOT=Path(__file__).resolve().parent
TEX=ROOT/'Assets/Textures'; MODELS=ROOT/'Assets/Models'; AUDIO=ROOT/'Assets/Audio'
TEX.mkdir(exist_ok=True,parents=True);MODELS.mkdir(exist_ok=True,parents=True);AUDIO.mkdir(exist_ok=True,parents=True)
RNG=np.random.default_rng(2266)

def fractal(h,w,seed,octaves=((32,.47),(128,.25),(512,.14),(2048,.08))):
    rng=np.random.default_rng(seed)
    out=np.zeros((h,w),dtype=np.float32)
    total=0
    for res,amp in octaves:
        y=min(h,res);x=min(w,res)
        n=rng.random((y,x),dtype=np.float32)
        sample=zoom(n,(h/y,w/x),order=1)[:h,:w]
        out+=amp*sample
        total+=amp
    return (out / total - .5)*2

def write_map(path,arr):
    if arr.dtype != np.uint8: arr=np.clip(arr,0,255).astype(np.uint8)
    Image.fromarray(arr).save(path,compress_level=1)

def texture_set(name,color,seed,mat='metal',size=4096):
    print('generating',name,size,flush=True)
    h=w=size
    rng=np.random.default_rng(seed)
    n=fractal(h,w,seed)
    fine=rng.random((h,w),dtype=np.float32)-.5
    yy,xx=np.indices((h,w),dtype=np.float32)
    if mat=='deck':
        diamond=(np.sin(xx*.45)*np.sin(yy*.45))**2
        line=(np.cos(xx*.018)**24 + np.cos(yy*.018)**24)*.18
        height=n*.19+fine*.13+diamond*.12+line
    elif mat=='rock':
        strata=np.sin(yy*.012+n*3.4)*.13
        height=n*.55+fine*.18+strata
    elif mat=='rust':
        patches=(n>.08).astype(np.float32)*.33
        hairline=np.abs(np.sin((xx+yy*1.7)*.087+n))**90*.15
        height=n*.35+fine*.23+patches+hairline
    elif mat=='ocean':
        height=(np.sin(xx*.019+np.sin(yy*.014)*.7)+np.cos(yy*.029+np.cos(xx*.009)*.4))*.18+n*.20+fine*.065
    elif mat=='glass':
        height=n*.14+fine*.085
    else:
        scratches=np.abs(np.sin(xx*.031 + n*2.8))**40*.075
        panel=np.maximum(np.abs(np.sin(xx*.0055))**100, np.abs(np.sin(yy*.0072))**100)*.09
        height=n*.24+fine*.13+scratches+panel
    # bolt pattern at 8 cm visible as dark dots for deck and hull
    if mat in ('metal','deck','rust'):
        boltx=(xx%270-135)**2;bolty=(yy%270-135)**2
        bolts=((boltx+bolty)<25).astype(np.float32)
        height+=bolts*.2
    mask=height*.40+n*.15
    if mat=='rust':
        rusty=np.clip((n-.01)*1.7,0,.75)
        c=np.stack([
            color[0]+mask*46+rusty*73,
            color[1]+mask*28-rusty*17,
            color[2]+mask*21-rusty*32],axis=-1)
    else:
        c=np.empty((h,w,3),dtype=np.float32)
        for k in range(3):c[:,:,k]=color[k]+mask*(42 if mat=='rock' else 29)+fine*12
    if mat in ('deck','metal','rust'):
        streak=(np.cos(xx*.15+n*15)**32)*3.2
        c=c-streak[:,:,None]
    write_map(TEX/(name+'_albedo.png'),c)
    del c
    # Normal based on derivative of surface height
    # pre-filter so normals are visible from medium distance
    dx=sobel(height,axis=1)/8;dy=sobel(height,axis=0)/8
    power=3.0 if mat in ('rock','rust','deck') else 1.8
    nx=-dx*power;ny=-dy*power; nz=np.ones_like(nx)
    norm=np.sqrt(nx*nx+ny*ny+nz*nz)
    normals=np.stack([((nx/norm)*.5+.5)*255,((ny/norm)*.5+.5)*255,((nz/norm)*.5+.5)*255],axis=2)
    write_map(TEX/(name+'_normal.png'),normals)
    del normals,nx,ny,nz,norm,dx,dy
    metallic={'rock':15,'deck':80,'rust':145,'glass':50,'ocean':25}.get(mat,181)
    smooth={'rock':80,'deck':116,'rust':78,'glass':222,'ocean':215}.get(mat,164)
    metal=np.empty((h,w,4),dtype=np.uint8)
    metal[:,:,0]=np.clip(metallic+height*23,0,255)
    metal[:,:,1]=0
    metal[:,:,2]=0
    metal[:,:,3]=np.clip(smooth+n*24+fine*14,0,255)
    write_map(TEX/(name+'_metallic.png'),metal)
    del height,metal,n,fine,xx,yy

SETS=[
    ('naval_hull',(69,88,102),1601,'metal',4096),
    ('naval_deck',(89,94,94),1602,'deck',4096),
    ('naval_rust',(107,82,66),1603,'rust',2048),
    ('naval_dark',(50,62,70),1604,'metal',4096),
    ('rubber_black',(36,38,44),1605,'metal',2048),
    ('coastal_rock',(89,94,94),1606,'rock',2048),
    ('submarine_paint',(67,80,90),1607,'metal',4096),
    ('naval_white',(173,180,180),1608,'metal',2048),
    ('antifoul_red',(108,49,42),1609,'rust',2048),
    ('naval_glass',(70,109,134),1610,'glass',2048),
]
for name,color,seed,mat,size in SETS:
    if not (TEX/(name+'_metallic.png')).exists():texture_set(name,color,seed,mat,size)

if not (TEX/'ocean_normal.png').exists():
    print('ocean textures',flush=True)
    h=w=4096
    rng=np.random.default_rng(420)
    noise=fractal(h,w,444,((24,.45),(128,.28),(512,.18),(2048,.10)))
    xx,yy=np.indices((h,w),dtype=np.float32)
    height=np.sin(xx*.032+np.cos(yy*.012)*2)*.25+np.cos(yy*.037)*.19+noise*.24+rng.random((h,w),dtype=np.float32)*.06
    dx=sobel(height,axis=1)/8;dy=sobel(height,axis=0)/8
    nx=-dx*3.2;ny=-dy*3.2;nz=np.ones_like(nx)
    d=np.sqrt(nx*nx+ny*ny+nz*nz)
    n=np.stack([((nx/d)*.5+.5)*255,((ny/d)*.5+.5)*255,((nz/d)*.5+.5)*255],axis=2)
    write_map(TEX/'ocean_normal.png',n)
    foam=np.clip((height+.4)*1.8+noise*.48,0,1)
    foam=np.asarray(foam*255,dtype=np.uint8)
    write_map(TEX/'ocean_foam.png',foam)

# source sky panorama for future cubemap import (not automatically used by Built-in procedural sky)
if not (TEX/'atmosphere_clouds_8k.png').exists():
    print('sky panorama',flush=True)
    h,w=2048,8192
    n=fractal(h,w,908,((16,.36),(64,.26),(256,.19),(1024,.10)))
    y=np.arange(h,dtype=np.float32)[:,None]
    grad=np.clip(1-y/h,.1,1)
    sky=np.empty((h,w,3),dtype=np.float32)
    haze=np.exp(-((y-h*.70)/(h*.115))**2)
    clouds=np.clip((n-.07)*1.8,0,.72)
    for k,(a,b) in enumerate([(57,146),(88,180),(122,206)]):
        sky[:,:,k]=b*grad + a*(1-grad)+clouds*(198 if k==0 else 183)+haze*14
    write_map(TEX/'atmosphere_clouds_8k.png',sky)

# Procedural audio (44.1 kHz mono, original sounds)
RATE=44100

def wav(name,arr):
    arr=np.asarray(arr,dtype=np.float32)
    arr=np.nan_to_num(arr)
    arr/=max(1.,np.max(np.abs(arr))*1.05)
    path=AUDIO/name
    with wave.open(str(path),'wb') as w:
        w.setnchannels(1);w.setsampwidth(2);w.setframerate(RATE)
        w.writeframes((arr*32767).astype('<i2').tobytes())

def sound(name,duration,kind,seed):
    print('sound',name,flush=True)
    rng=np.random.default_rng(seed)
    n=int(RATE*duration);t=np.arange(n,dtype=np.float32)/RATE
    noise=rng.standard_normal(n).astype(np.float32)
    from scipy.signal import butter,sosfilt
    def low(x,cut):return sosfilt(butter(4,cut,fs=RATE,output='sos'),x).astype(np.float32)
    def high(x,cut):return x-low(x,cut)
    if kind=='cannon':
        env=np.exp(-t*4)
        wavev=(low(noise,340)+np.sin(2*np.pi*(95*t+22*t*t))*.6)*env
        wavev+=.25*high(noise,2400)*np.exp(-t*16)
    elif kind=='missile':
        env=np.minimum(1,t*8)*np.exp(-t*.6)
        wavev=(low(noise,1000)*.4+np.sin(2*np.pi*(190*t+90*t*t))*.3)*env
        wavev+=high(noise,3000)*.05*env
    elif kind=='impact':
        wavev=low(noise,880)*np.exp(-t*11)+np.sin(2*np.pi*160*t)*np.exp(-t*5)*.3
    elif kind=='explosion':
        wavev=low(noise,160)*.9*np.exp(-t*1.4) +low(noise,650)*.45*np.exp(-t*2)
        delay=int(.13*RATE);wavev[delay:]+=wavev[:-delay]*.27
    elif kind=='sea':
        swell=low(noise,520)
        slow=low(rng.standard_normal(n).astype(np.float32),.8)
        wavev=(swell*.45+high(noise,1500)*.03)*(np.clip(.62+.12*np.sin(t*1.4)+slow*.07,.2,.9))
        wavev*=np.minimum(1,t*.2)*np.minimum(1,(duration-t)*.2)
    elif kind=='engine':
        pulse=np.sin(2*np.pi*24*t)
        wavev=(pulse*.25+np.sin(2*np.pi*48*t)*.18+low(noise,450)*.28)*(.75+.09*np.sin(t*2))
        wavev*=np.minimum(1,t*.35)*np.minimum(1,(duration-t)*.4)
    elif kind=='radar':
        wavev=np.sin(2*np.pi*(1000*t+1100*t*t))*.32*np.exp(-t*7)
    elif kind=='win':
        wavev=np.zeros_like(t)
        for i,freq in enumerate([392,523.25,659.25,784,1046.5]):
            start=.2*i;end=start+.9
            active=(t>=start)&(t<end)
            a=t[active]-start
            wavev[active]+=np.sin(2*np.pi*freq*a)*.2*np.minimum(1,a*9)*np.exp(-a*2)
    elif kind=='alarm':
        wavev=np.sin(2*np.pi*(420+80*np.sin(t*3))*t)*.22*(.55+.45*np.sin(t*8)**2)*np.minimum(1,(duration-t)*.8)
    else:wavev=np.zeros_like(t)
    wav(name,wavev)

SOUNDS=[('cannon_boom.wav',3,'cannon'),('missile_launch.wav',4,'missile'),('metal_impact.wav',2,'impact'),('ship_explosion.wav',8,'explosion'),('ocean_wind.wav',44,'sea'),('diesel_engine.wav',22,'engine'),('radar_ping.wav',1.5,'radar'),('mission_complete.wav',3.5,'win'),('hull_alarm.wav',7,'alarm')]
for i,(name,dur,kind) in enumerate(SOUNDS):
    if not (AUDIO/name).exists():sound(name,dur,kind,100+i)

# Detailed procedural OBJ model writer. Triangular faces + UV coordinate for each vertex.
class OBJ:
    def __init__(self):self.lines=[];self.idx=0
    def mesh(self,name,verts,faces,uv=None):
        if not verts or not faces:return
        start=self.idx+1;self.lines.append('o '+name)
        for v in verts:self.lines.append('v %.4f %.4f %.4f'%tuple(v))
        if uv is None:uv=[(v[0]*.12,v[2]*.12) for v in verts]
        for p in uv:self.lines.append('vt %.5f %.5f'%tuple(p))
        for f in faces:
            self.lines.append('f '+' '.join('%d/%d'%(start+i,start+i) for i in f))
        self.idx+=len(verts)
    def box(self,name,center,size):
        x,y,z=center;w,h,d=[v*.5 for v in size]
        v=[(x-w,y-h,z-d),(x+w,y-h,z-d),(x+w,y+h,z-d),(x-w,y+h,z-d),
           (x-w,y-h,z+d),(x+w,y-h,z+d),(x+w,y+h,z+d),(x-w,y+h,z+d)]
        f=[(0,2,1),(0,3,2),(4,5,6),(4,6,7),(0,1,5),(0,5,4),(3,7,6),(3,6,2),(1,2,6),(1,6,5),(0,4,7),(0,7,3)]
        self.mesh(name,v,f)
    def cylinder(self,name,center,radius,length,axis=(0,1,0),segments=12,taper=1):
        axis=np.asarray(axis,dtype=float);axis/=np.linalg.norm(axis)
        right=np.cross(axis,np.array((0,1,0)))
        if np.linalg.norm(right)<.01:right=np.cross(axis,np.array((1,0,0)))
        right/=np.linalg.norm(right);up=np.cross(axis,right)
        center=np.asarray(center,float);v=[]
        for y,r in [(-.5,radius),(.5,radius*taper)]:
            for i in range(segments):
                a=i*math.pi*2/segments
                p=center+axis*length*y+right*math.cos(a)*r+up*math.sin(a)*r
                v.append(p.tolist())
        f=[]
        for i in range(segments):
            j=(i+1)%segments
            f.extend([(i,j,i+segments),(j,j+segments,i+segments)])
        for i in range(1,segments-1):f.append((0,i+1,i));f.append((segments,segments+i,segments+i+1))
        self.mesh(name,v,f)
    def bar(self,name,a,b,radius=.08,segments=8):
        d=np.asarray(b)-np.asarray(a)
        self.cylinder(name,(np.asarray(a)+np.asarray(b))*.5,radius,float(np.linalg.norm(d)),d,segments)
    def hull(self,name,length,beam,deck_height,draft,sub=False):
        rings=100;segments=36
        v=[];uv=[];f=[]
        for j in range(rings+1):
            t=j/rings;z=(t-.5)*length
            bowshape=(max(.012,math.sin(math.pi*t)))**(.24 if not sub else .47)
            bw=beam*bowshape*(.8+.2*math.cos((t-.5)*1.9))
            for i in range(segments):
                a=2*math.pi*i/segments
                x=bw*math.cos(a)
                y=deck_height-draft*(1-math.sin(a))*.5
                if not sub and t>.77:y+= (t-.77)*1.4
                if sub:y=1.1+math.sin(a)*min(draft*.50,3.7)
                v.append((x,y,z));uv.append((i/segments*2,j/rings*8))
        for j in range(rings):
            for i in range(segments):
                k=j*segments+i;k2=j*segments+(i+1)%segments
                f.append((k,k2,k+segments));f.append((k2,k2+segments,k+segments))
        self.mesh(name,v,f,uv)
    def deck(self,name,length,width,y):
        verts=[];faces=[];uv=[];seg=90
        for j in range(seg+1):
            t=j/seg;z=(t-.5)*length; half=width*(max(.01,math.sin(math.pi*t)))**.25
            for k in range(9):
                x=(k/8*2-1)*half
                verts.append((x,y+(.2 if .72<t<.92 else 0),z));uv.append((k/8*2,j/seg*9))
        for j in range(seg):
            for k in range(8):
                a=j*9+k;b=a+1;c=a+9;d=c+1
                faces.append((a,c,b));faces.append((b,c,d))
        self.mesh(name,verts,faces,uv)
    def write(self,path):
        path.write_text('# NAVAL STRIKE original procedural ship mesh - free to use\n'+'\n'.join(self.lines)+'\n')
        print('model',path.name, round(path.stat().st_size/1024/1024,1),'MB',flush=True)

def make_ship(kind,out):
    obj=OBJ()
    isSub=kind=='sub';L,B=(68,5.6) if isSub else (82,6.2) if kind=='frigate' else (106,8.1)
    deckY=3 if not isSub else 1.25
    obj.hull('underhull_red_waterline',L,B,deckY,8.5,isSub)
    if not isSub:
        obj.deck('deck_nonskid',L-5,B*.92,deckY+.15)
        obj.box('deck_helipad', (0,deckY+.32,-L*.29),(B*1.55,.35,L*.22))
        obj.box('bridge_lower', (0,deckY+5.4,0),(B*1.65,6.2,24))
        obj.box('bridge_upper',(0,deckY+10.3,5),(B*1.25,4.5,15))
        obj.box('bridge_glass_01',(0,deckY+11.5,12.6),(B*1.18,2.1,.55))
        for side in [-1,1]:
            obj.box('bridge_glass_side', (side*B*.68,deckY+11.2,4.5),(.4,2.0,10))
            for i in range(17):
                z=-L*.40+i*(L*.80/16)
                obj.bar('rail_post_portstarboard',(side*B*.90,deckY+.15,z),(side*B*.90,deckY+1.25,z),.085)
            obj.bar('rail_upper',(side*B*.90,deckY+1.22,-L*.40),(side*B*.90,deckY+1.22,L*.40),.062)
        for z in [L*.28,-L*.20]:
            obj.cylinder('turret_armored_base',(0,deckY+2.2,z),B*.48,2.0,segments=20)
            obj.box('turret_main_housing',(0,deckY+3.1,z),(B*.85,3.8,B*.9))
            for x in [-.83,.83]:
                obj.cylinder('cannon_barrel',(x,deckY+3.1,z+10),.40,16,(0,0,1),segments=12,taper=.85)
        for z in [-L*.10,L*.12]:
            for x in [-B*.32,B*.32]:
                obj.box('missile_vls_banks',(x,deckY+.9,z),(B*.32,1.2,9))
                for r in range(5):
                    for c in range(2):
                        obj.cylinder('missile_tube_cap',(x+(c-.5)*1.3,deckY+1.60,z+(r-2)*1.4),.55,.2,segments=12)
        # radars, masts, antennas and support beams
        obj.cylinder('mast_main',(0,deckY+19,6),.9,20,segments=14,taper=.40)
        obj.bar('radar_mast_crossarm',(-6,deckY+26,6),(6,deckY+26,6),.25)
        obj.box('radar_array',(0,deckY+27,8),(9,3,1.4))
        for x in [-4,4]:
            obj.bar('antenna',(x,deckY+18,4),(x,deckY+32,4),.07)
        for z in [-L*.20,-L*.11]:
            obj.cylinder('funnel_exhaust',(0,deckY+9,z),1.8,8,segments=16)
        for side in [-1,1]:
            obj.box('lifeboat_raft',(side*B*.84,deckY+3,-L*.18),(1.6,1.7,5))
            for z in [-L*.32,L*.36]:
                obj.cylinder('anchor_winch',(side*B*.49,deckY+.75,z),.55,1.4,segments=12)
        for z in [x*L*.07 for x in range(-5,6)]:
            for side in [-1,1]:
                obj.box('deck_equipment_panel',(side*B*.76,deckY+.58,z),(.5,.7,2.8))
    else:
        obj.deck('sub_deck_rails',L-8,B*.78,1.7)
        obj.box('submarine_sail',(0,6.3,-3),(B*.9,9.8,12))
        obj.box('glass_sail_window',(0,9.7,3.2),(B*.7,1.5,.7))
        obj.cylinder('periscope_mast',(0,14.0,-2),.28,9,segments=12)
        for x in [-1.6,1.6]:
            obj.cylinder('sub_antenna',(x,14,-4),.17,8,segments=12)
        for z in [-21,-16,-10,16,22]:
            for x in [-B*.76,B*.76]:
                obj.cylinder('torpedo_hatches',(x,1.7,z),.75,.3,segments=16)
        obj.cylinder('propeller_shaft',(0,0,-L*.48),.95,7,(0,0,1),segments=14)
        for angle in range(5):
            a=angle*math.pi*2/5
            obj.box('propeller_blade',(math.cos(a)*2,math.sin(a)*2,-L*.49),(.45,3.8,.3))
        for side in [-1,1]:
            for z in [-19,-12,-5,4,11,18]:
                obj.bar('deck_safety_rail',(side*B*.75,2,z),(side*B*.75,3.2,z),.065)
    obj.write(MODELS/out)

make_ship('destroyer','Destroyer_106m.obj')
make_ship('frigate','Frigate_82m.obj')
make_ship('sub','Submarine_66m.obj')
print('ALL ASSETS CREATED',flush=True)
