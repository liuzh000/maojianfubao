from pathlib import Path
import json
from PIL import Image, ImageFont, ImageDraw, ImageOps

root=Path(__file__).resolve().parent
data=json.loads((root/'qa'/'story-timeline.json').read_text(encoding='utf-8-sig'))
titles={0:'黑柴翻肚皮，睡得很香',1:'黄柴醒了，看看黑柴',2:'悄悄走过去…',3:'闻一闻，伸爪招惹',4:'黑柴被吵醒：呲牙、假咬',5:'两只柴犬开始打闹',6:'闹累了，坐下休息',-1:'一起歇一会儿'}
font=ImageFont.truetype('C:/Windows/Fonts/msyh.ttc',24)
cache={};pictures=[];laststage=-2;stage_ranges=[];camera_width=1000.;camera_left=0.
for record in data['records']:
 scene=Image.new('RGBA',(data['width'],data['height']),'#eee8dd');bounds=[]
 if record['stage']!=laststage:stage_ranges.append({'stage':record['stage'],'title':titles[record['stage']],'time':round(record['time'],1)});laststage=record['stage']
 for dog in record['dogs']:
  key=(dog['id'],dog['state'],dog['frame'],dog['facing'])
  if key not in cache:
   im=Image.open(root/'assets'/dog['id']/dog['state']/f"{dog['frame']:02d}.png").convert('RGBA')
   im=im.resize((round(dog['width']),round(dog['height'])),Image.Resampling.LANCZOS)
   if dog['facing']<0:im=ImageOps.mirror(im)
   cache[key]=im
  scene.alpha_composite(cache[key],(round(dog['x']),round(dog['y'])))
  b=cache[key].getbbox();bounds.append((dog['x']+b[0],dog['y']+b[1],dog['x']+b[2],dog['y']+b[3]))
 left=min(b[0] for b in bounds);right=max(b[2] for b in bounds);top=min(b[1] for b in bounds);bottom=max(b[3] for b in bounds)
 target_width=min(1000,max(460,right-left+100,(bottom-top+60)*750/340))
 camera_width+=(target_width-camera_width)*.10
 target_left=max(0,min(data['width']-camera_width,(left+right-camera_width)/2));camera_left+=(target_left-camera_left)*.10
 camera_height=camera_width*340/750
 view=scene.crop((round(camera_left),round(data['height']-camera_height),round(camera_left+camera_width),data['height'])).resize((750,340),Image.Resampling.LANCZOS)
 canvas=Image.new('RGBA',(750,395),'#eee8dd');canvas.alpha_composite(view,(0,55));draw=ImageDraw.Draw(canvas);draw.text((24,14),titles[record['stage']],font=font,fill='#59483a')
 pictures.append(canvas.convert('RGB'))
pictures[0].save(root/'qa'/'story-preview.gif',save_all=True,append_images=pictures[1:],duration=data['frame_ms'],loop=0,optimize=True)
(root/'qa'/'story-preview-report.json').write_text(json.dumps({'ok':True,'frames':len(pictures),'seconds':round(len(pictures)*data['frame_ms']/1000,1),'stages':stage_ranges,'source':'Actual C# Life state machine timeline and Art.FrameIndex; deterministic composition of generated sprites, with a smoothly following preview camera.'},ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'frames':len(pictures),'stage_order':[s['stage'] for s in stage_ranges]}))
