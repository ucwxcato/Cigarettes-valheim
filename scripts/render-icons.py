"""Renders the variants' inventory icons from the converted models. Run from the project root after convert-model.py."""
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
        iu=np.clip((uv[:,0]*256).astype(int),0,255);iv=np.clip(((1-uv[:,1])*256).astype(int),0,255)
        zb[gy[k],gx[k]]=z[k];img[gy[k],gx[k],:3]=np.clip(B[iv,iu]*(.42+.7*np.clip(nn@l,0,1))[:,None]+E[iv,iu]*1.6,0,255);img[gy[k],gx[k],3]=255
    return img

for k in('swamp','frost','plains','yggdrasil'):
    m=load('cig_'+k);r=1.7 if k!='yggdrasil' else 1.45;V=m[0]*[r,r,1]
    im=raster(m,V,rz(38)@rx(-12)@ry(75)@rz(200),512*.84,np.array([0,0,.5]),512,512)
    ic=Image.fromarray(im.astype(np.uint8),'RGBA');b=ic.getbbox();print(k,b);assert b[0]>0 and b[1]>0 and b[2]<512 and b[3]<512
    ic=ic.resize((128,128),Image.LANCZOS);ic.save(A+'icon_'+k+'.png',optimize=True)
