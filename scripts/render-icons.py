"""Renders the variants' inventory icons from the converted models. Run from the project root after convert-model.py and convert-pipe.py."""
import struct,numpy as np
from PIL import Image
A='src/CigarettesWithBuffs/Assets/'
def load(n):
    b=open(A+n+'.bin','rb').read();nv,ni=struct.unpack('<ii',b[:8]);f=np.frombuffer(b,'<f4',nv*8,8)
    return f[:nv*3].reshape(-1,3),f[nv*3:nv*6].reshape(-1,3),f[nv*6:].reshape(-1,2),np.frombuffer(b,'<u2',ni,8+nv*32).reshape(-1,3),*[np.asarray(Image.open(A+n+s).convert('RGB')).astype(float) for s in('_base.png','_emissive.png')]
def rx(d):c,s=np.cos(np.radians(d)),np.sin(np.radians(d));return np.array([[1,0,0],[0,c,-s],[0,s,c]])
def ry(d):c,s=np.cos(np.radians(d)),np.sin(np.radians(d));return np.array([[c,0,s],[0,1,0],[-s,0,c]])
def rz(d):c,s=np.cos(np.radians(d)),np.sin(np.radians(d));return np.array([[c,-s,0],[s,c,0],[0,0,1]])
def raster(m,V,R,scale,ctr,W,H,img=None,zb=None,cull=True):
    v,n,t,T,B,E=m;P=(V-ctr)@R.T;Q=n@R.T;X=P[:,0]*scale+W/2;Y=H/2-P[:,1]*scale;Z=P[:,2]
    if img is None: img=np.zeros((H,W,4));zb=np.full((H,W),1e9)
    l=np.array([.35,.6,-.72]);l/=np.linalg.norm(l)
    for a in T:
        x,y=X[a],Y[a];d=(x[1]-x[0])*(y[2]-y[0])-(x[2]-x[0])*(y[1]-y[0])
        if d<=1e-9 and cull: continue   # same back-face culling as Unity
        gx,gy=np.meshgrid(np.arange(max(0,int(x.min())),min(W,int(x.max())+2)),np.arange(max(0,int(y.min())),min(H,int(y.max())+2)))
        p=((gx-x[0])*(y[2]-y[0])-(x[2]-x[0])*(gy-y[0]))/d;q=((x[1]-x[0])*(gy-y[0])-(gx-x[0])*(y[1]-y[0]))/d
        z=Z[a[0]]+p*(Z[a[1]]-Z[a[0]])+q*(Z[a[2]]-Z[a[0]]);k=(p>=0)&(q>=0)&(p+q<=1);k&=z<zb[gy,gx]
        if not k.any(): continue
        w=np.stack([1-p[k]-q[k],p[k],q[k]],1);uv=w@t[a];nn=w@Q[a];nn/=np.linalg.norm(nn,axis=1)[:,None]+1e-9
        iu=np.clip((uv[:,0]*len(B)).astype(int),0,len(B)-1);iv=np.clip(((1-uv[:,1])*len(B)).astype(int),0,len(B)-1)
        zb[gy[k],gx[k]]=z[k];img[gy[k],gx[k],:3]=np.clip(B[iv,iu]*(.42+.7*np.clip(nn@l,0,1))[:,None]+E[iv,iu]*1.6,0,255);img[gy[k],gx[k],3]=255
    return img

for k in('swamp','frost','plains','yggdrasil','blueberry','seadog','ashen','northern'):
    m=load('cig_'+k);r=dict(yggdrasil=1.45,blueberry=1.4,ashen=1.5).get(k,1.7);V=m[0]*[r,r,1]
    im=raster(m,V,rz(38)@rx(-12)@ry(75)@rz(200),512*.84,np.array([0,0,.5]),512,512)
    ic=Image.fromarray(im.astype(np.uint8),'RGBA');b=ic.getbbox();print(k,b);assert b[0]>0 and b[1]>0 and b[2]<512 and b[3]<512
    ic=ic.resize((128,128),Image.LANCZOS);ic.save(A+'icon_'+k+'.png',optimize=True)

# The pipe: one icon for the empty pipe, and one with colored smoke for each filling.
m=load('pipe');c=(m[0].max(0)+m[0].min(0))/2;R=rx(-28)@ry(90)
fillings=dict(dandelion=((1,.45,.15),(225,225,214)),thistle=((.3,.55,1),(120,165,255)),barley=((1,.65,.2),(255,215,110)),cloudberry=((1,.4,.1),(255,150,80)),magecap=((.7,.3,1),(190,120,255)))
for k,(ember,smoke) in dict(empty=((0,0,0),None),**fillings).items():
    im=raster((*m[:5],m[5]*np.array(ember)),m[0],R,455,c,512,512)
    im[...,:3]=np.clip(im[...,:3]*1.25,0,255)
    ic=Image.fromarray(im.astype(np.uint8),'RGBA');b=ic.getbbox();assert b[0]>0 and b[1]>0 and b[2]<512 and b[3]<512,b
    if smoke:
        e=(np.array([.065,-.329,.883])-c)@R.T*455;x0,y0=256+e[0],256-e[1]
        gy,gx=np.mgrid[0:512,0:512];a=np.zeros((512,512))
        for t in np.linspace(0,1,60):
            r=12+34*t;a=np.maximum(a,np.exp(-((gx-x0-26*np.sin(t*7)*t**.5)**2+(gy-y0+t*(y0-55))**2)/(2*(r*.55)**2))*(1-t*.55))
        puff=np.dstack([np.full((512,512,3),smoke),np.clip(a*235,0,255)]).astype(np.uint8)
        ic=Image.alpha_composite(ic,Image.fromarray(puff,'RGBA'))
    ic.resize((128,128),Image.LANCZOS).save(A+'icon_pipe'+('_'+k if smoke else '')+'.png',optimize=True)
