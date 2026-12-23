from PIL import Image, ImageFilter
import numpy as np

def component_groups(image,tight=False):
 # Exclude saturated red/yellow background key contamination from pose extraction.
 # These exact neon ranges are outside the photographed dogs' fur/tongue palette.
 rgba=np.array(image);r,g,b=rgba[:,:,0],rgba[:,:,1],rgba[:,:,2]
 foreign=((r>210)&(g<55)&(b<70))|((r>215)&(g>210)&(b<70))
 rgba[foreign,3]=0;image=Image.fromarray(rgba)
 alpha=image.getchannel('A')
 # Locate coherent pose groups, rather than assuming the generator aligned an exact grid.
 step=2 if tight else 4
 small=(alpha if tight else alpha.filter(ImageFilter.MaxFilter(3))).resize((image.width//step,image.height//step),Image.Resampling.BOX)
 mask=np.array(small)>(210 if tight else 72)
 h,w=mask.shape;labels=np.zeros((h,w),np.int32);found=[];label=0
 for y in range(h):
  for x in range(w):
   if not mask[y,x] or labels[y,x]:continue
   label+=1;stack=[(y,x)];labels[y,x]=label;count=0;x0=x1=x;y0=y1=y
   while stack:
    cy,cx=stack.pop();count+=1;x0=min(x0,cx);x1=max(x1,cx);y0=min(y0,cy);y1=max(y1,cy)
    for dy,dx in [(-1,0),(1,0),(0,-1),(0,1),(-1,-1),(-1,1),(1,-1),(1,1)]:
     yy=cy+dy;xx=cx+dx
     if 0<=yy<h and 0<=xx<w and mask[yy,xx] and not labels[yy,xx]:labels[yy,xx]=label;stack.append((yy,xx))
   if count>max(180,h*w*.005):found.append({'id':label,'pixels':count,'bbox':[x0,y0,x1+1,y1+1]})
 found.sort(key=lambda g:g['pixels'],reverse=True)
 if len(found)<8:
  if not tight:return component_groups(image,tight=True)
  raise ValueError('Expected 8 separated pose groups; found '+str(len(found))+' '+str(found))
 # The eight largest connected animal silhouettes are the primary groups.
 found=found[:8];found.sort(key=lambda g:(g['bbox'][1]+g['bbox'][3])/2)
 groups=[];full_labels=Image.fromarray(labels).resize(image.size,Image.Resampling.NEAREST)
 lab=np.array(full_labels)
 for row in range(2):
  poses=sorted(found[row*4:(row+1)*4],key=lambda g:g['bbox'][0])
  for g in poses:
   # Grow the selected component just enough to preserve antialiased fur fringes.
   selected=Image.fromarray(np.uint8(lab==g['id'])*255).filter(ImageFilter.MaxFilter(9))
   select=np.array(selected);select[(lab>0)&(lab!=g['id'])]=0
   a=np.minimum(np.array(alpha),select);bbox=Image.fromarray(np.uint8(a>24)*255).getbbox()
   if not bbox:raise ValueError('Empty pose')
   if bbox[0]<1 or bbox[1]<1 or bbox[2]>=image.width or bbox[3]>=image.height:raise ValueError('Pose touches image outer edge: '+str(bbox))
   isolated=image.copy();isolated.putalpha(Image.fromarray(a));groups.append((isolated,bbox))
 return groups

if __name__=='__main__':
 from pathlib import Path
 for p in Path(__file__).parent.joinpath('generated').glob('*.png'):
  if p.stem.endswith('-rejected'):continue
  try:print(p.stem,[(b) for _,b in component_groups(Image.open(p).convert('RGBA'))])
  except Exception as e:print(p.stem,str(e))
