const approved=[0,7,37,77,201]
function original(i){
 let [x,y,w,h,l,t]=coords[i],img=images[[0,1,4,5,2][Math.floor(i/48)]],q=i>=192?.76:1
 let c=cvs(240,190),d=ctx(c);d.imageSmoothingQuality='high';d.drawImage(img,x,y,w,h,l,t,w*q,h*q)
 return c
}
const result={}

function grid(fn,labels=true){
 for(let g=0;g<3;g++){
 let c=cvs(12*146,6*120),d=ctx(c);d.fillStyle='#fbecf0';d.fillRect(0,0,c.width,c.height)
 for(let j=0;j<72;j++){
 let i=g*72+j;if(i>=120&&i<132)continue
 let x=j%12*146,y=Math.floor(j/12)*120
 d.drawImage(fn(i),47,76,146,114,x,y,146,114)
 if(labels){d.fillStyle='#962756';d.font="bold 12px Arial";d.fillText(i,x+4,y+13)}
 }
 result['vis'+g]=url(c,'jpeg',.952)
 }
}


// Torso centre and front axis, then rotation and hem offsets for bent poses.
// The 12 frames of Chanel do not get any character clothing.
const anchors={
  6:[118,119],7:[116,120],8:[118,118],9:[116,119],10:[117,118],11:[116,118],
  12:[114,129,24,-1],13:[116,128,19,0],14:[114,127,21,-3],15:[116,129,23,-2],16:[115,127,19,-4],17:[118,124,18],
  23:[110,124,22],27:[115,126,12],30:[119,128,18],31:[121,126,10],32:[123,130,9,-6],33:[129,129,-6,0],34:[120,120,0,-3],
  36:[119,121,4,0],38:[119,121,5],39:[119,122,6],40:[120,124,8],41:[137,130,37,3],
  43:[115,130,22,-6],44:[116,132,24,-6],45:[115,118],46:[113,117],47:[117,121,7],
  55:[120,117],56:[119,119],57:[119,117],58:[118,117],59:[118,116],
  61:[119,124,6],62:[117,126,10],63:[117,134,21,-5],64:[116,128,19,-7],65:[117,113,-5,0],
  70:[118,117,2],72:[117,122],73:[118,121],74:[116,117,-2],75:[119,119],76:[113,113,-7],94:[119,124,10],95:[121,119],
  96:[115,114,-1],97:[118,112,-10],98:[117,120,-12],99:[119,123,9],100:[118,124,10],101:[118,125,11,-3],
  103:[119,124,11],104:[117,138,20,-3],105:[117,134,20,-3],106:[117,134,20,-3],107:[116,127,21,-2],
  115:[113,124,9],119:[117,130,15],134:[116,120,7],135:[114,118,9],136:[113,117,7],137:[116,119,7],
  144:[120,123],145:[120,123],146:[120,122],147:[119,121],148:[120,123],149:[120,123,0,4],
  158:[120,122],164:[118,120],186:[118,121,6],187:[118,119],188:[117,119],
  192:[120,120],193:[118,118,2],194:[117,121,5],195:[111,116,9],196:[114,120,7],197:[115,118,6],198:[115,120,8],199:[114,121,8],
  200:[114,124,10],201:[112,122,10],202:[113,123,10],203:[118,125,6],204:[113,121,5],205:[114,123,8],206:[115,124,8],
  207:[113,122,9],208:[113,123,9],209:[116,124,8],210:[118,122,4],211:[120,122,2],212:[120,120,0,-2],213:[118,119,0,-1],
}
const between=(n,a,b)=>n>=a&&n<=b
const bound=(v,a,b)=>Math.max(a,Math.min(b,v))
function rig(i){
 const [hip,neck,tilt=0,add=0]=anchors[i]||[120,121]
 const y=coords[i][6]+add
 const flat=[36,37,38,39,40,54,55,56,57,58,59,144,145,146,147,148,149,168,169,170,171,172,173].includes(i)
 const crouch=[30,34,41,43,44,63,64,65,93,107,186,187].includes(i)
 const profile=between(i,6,17)||i===119
 const h=flat?29:crouch?27:i>=192?30:profile?32:35
 return {hip,neck,tilt,y,flat,crouch,profile,h}
}
// Preserve areas in front of the clothing. Most hands can be masked by skin
// colour. Props, dark phones, paws, and a few crossing arms need explicit limits.
function protectedPart(i,x,y){
 const a=x-120,b=y-coords[i][6]
 switch(i){
 case 41:return x<104||y<131||x>157
 case 42:return x>143
 case 43:return x>130&&y<175||x>142
 case 44:return x>136&&y<171||x>143
 case 45:case 46:case 47:return (x>123&&b< -2||x>137&&b<9)
 case 54:return x>122&&b<8&&x<151
 case 55:return x>135&&b< -5
 case 56:return x>124&&b< -2
 case 57:return x>112&&x<145&&b<10
 case 58:case 59:return x>120&&x<151&&b<5
 case 60:return (x-120)**2+(b+15)**2<218
 case 64:return x>148||x>131&&b<0
 case 65:return x>137||x>130&&b<6
 case 78:return x>111&&x<138&&b<19
 case 79:case 80:return x>124&&b< -13
 case 81:case 82:return x>124&&b< -1
 case 83:return Math.abs(x-123)<16&&b< -4
 case 90:case 91:return Math.abs(a)<16&&b<0
 case 104:case 105:case 106:return x>142&&b<15
 case 110:return x>115&&b<2
 case 111:case 112:case 113:return x>136&&b< -3
 case 134:case 135:case 136:case 137:return x>122&&b< -7
 case 144:case 145:case 146:case 147:case 148:return x>120&&x<159&&b> -21&&b<32
 case 156:case 157:case 158:case 159:case 160:case 161:return x>122&&b< -6
 case 162:case 163:return x>113&&b< -6
 case 168:case 169:case 170:case 171:case 172:case 173:return x>122+.38*(-b)&&x<156+.36*(-b)&&b<2
 case 179:return x>115&&b< -5
 }
 return false
}
function geometry(i,src){
 const g=rig(i),{hip,neck,y:Y,h,flat,crouch,profile,tilt}=g,axis=Math.tan(tilt*Math.PI/180)
 const pixels=ctx(src).getImageData(0,0,240,190).data
 const labels=new Uint8Array(240*190),lum=new Uint8Array(labels.length)
 for(let y=Math.max(74,coords[i][8]+16,Y-h-3);y<190;y++)for(let x=44;x<196;x++){
  let j=y*240+x,o=j*4,r=pixels[o],v=pixels[o+1],b=pixels[o+2],a=pixels[o+3]
  if(a<165)continue
  if(protectedPart(i,x,y)){labels[j]=3;continue}
  let seam=y-Y-bound(axis*(x-hip),-6,6)
  if([27,76,98,115].includes(i)&&x>hip+10&&seam>-1-(x-hip)*.4)seam=1
  let mid=hip+(neck-hip)*bound(-seam/h,0,1)
  const fabric=r>13&&v>10&&b>=10&&v>r*.72&&b>r*.66&&r-b>=-13&&r-v>=-9&&r-v<=21&&r-b<25&&r<=138
  if(r>135&&r-v>23&&r-b>27){labels[j]=4;continue}
  if(!fabric)continue
  lum[j]=(r+v+b)/3
  if(seam<0 && y>Y-h-3 && Math.abs(x-mid)<(profile?25:34))labels[j]=1
  if(seam>=0 && Math.abs(x-hip)<(flat?59:crouch?51:68))labels[j]=2
 }
 const occlude=(j)=>{if(labels[j]===3||labels[j]===4)return true
  if(lum[j]>32)return false
  return [j-1,j+1,j+240,j-240,j-241,j+241,j+239,j-239].some(v=>labels[v]>=3)}
 return {...g,labels,lum,pixels,occlude}
}
function canvas(f){
 let c=cvs(240,190),d=ctx(c);d.lineJoin=d.lineCap='round';d.imageSmoothingQuality="high";f(d);return c
}
function textile(i,g,k,top){
 let {hip,neck,y,h,flat,crouch,profile,tilt}=g
 const mid=(hip+neck)*.5,angle=tilt*Math.PI/180
 if(top){
  const cx=mid+(profile?12:3),cy=y-h*.46
  let body=profile?1:i>=192?4:flat?2:0
  return canvas(d=>{
    let [deep,base,lit,shadow,rib]=tees[k]
    d.fillStyle=gradient(d,cx-32,cy-3,cx+27,cy,shadow,base,lit,base,shadow)
    d.fillRect(44,74,152,116)
    pivot(d,cx,cy,tilt,()=>{
      d.scale((profile?.95:1),h/[35,32,31,34,30][body])
      let [x,y]=poses[body].center
      d.translate(-x,-y)
      const p={...poses[body],center:[x,y,0,profile?15:28,profile?23:25],
       body:'M50 88H179V180H50Z',sleeves:[['M0 0','M0 0',0,0,2,2],['M0 0','M0 0',0,0,2,2]]}
      tee(d,p,k,body)
    })
  })
 }
 return canvas(d=>{
   const mini=k===0||k===3
   let [dark,mid,light]=[['#1c1422','#393040','#66546d'],['#211d36','#42445f','#666a8e'],['#395078','#779aca','#aec9eb'],['#966071','#e7cdd9','#ffeff4']][k]
   d.fillStyle=mid;d.fillRect(44,74,152,116)
   for(let t=-60;t<=60;t+=3)line(d,'M'+(hip+t)+' '+(y-9)+'l-3 73',dark+'25',.85)
   if(!mini){
     for(let j=0;j<2;j++){
      let foot=g.points[j],pos=flat?hip+(j?34:-28):foot?(.55*hip+.45*foot[0]+(j?7:-7)):hip+(j?14:-14)
      let level=y+(flat?12:crouch?10:j?16:13)
      if(profile){level-=4;pos-=4}
      pivot(d,pos,level,tilt+(j?4:-5),()=>{
        if(k===2){star(d,0,0,j?4.6:5.5,'#fff1dc',.94);dot(d,-1,-1,1,"white")}
        else {
         path(d,'M-6 -5L6 -4 5 5 1 7 -7 5Z',mid,dark,1.2)
         path(d,'M-7 -6L6 -5 6 -2 0 0 -7 -2Z',light,dark,1)
         line(d,'M-5 -1L-5 4 3 5','#dfbfbb',.7);dot(d,0,-3,1.1,'#fff2d6')
        }
      })
     }
   }
 })
}
function cloth(i,g,k,top){
 let {labels,lum,occlude,hip,y:Y,neck,h,flat,crouch,tilt,profile}=g
 let tex=textile(i,g,k,top),d=ctx(tex),im=d.getImageData(0,0,240,190),px=im.data
 for(let j=0;j<labels.length;j++){
   let o=4*j,x=j%240,y=Math.floor(j/240),l=lum[j]
   if(labels[j]!== (top?1:2)||occlude(j)){px[o+3]=0;continue}
   let shade=bound((l-10)/(top?41:55),.16,1.28)
   if(l>34)shade=.62+.38*shade
   if(top&&Math.abs(x-(hip+neck)*.5)>(profile?10:14)&&y<Y-6&&[1,2,3].some(t=>labels[j+t*240]===4)){
     let rib=tees[k][4]
     for(let b=0;b<3;b++)px[o+b]=parseInt(rib.slice(1+b*2,3+b*2),16)
   }
   for(let b=0;b<3;b++)px[o+b]=Math.min(255,px[o+b]*shade)
 }
 d.putImageData(im,0,0)
 if(!top){
   let type=flat?2:profile?1:i>=192?4:i===74||i===76?3:0
   let extras=canvas(pen=>{
    let t=poses[type], [X,R,a]=t.detail
    pivot(pen,hip+(profile?5:0),Y+1,tilt-a,()=>{
     pen.scale(flat?.97:crouch?1.1:profile?.89:1,flat?.88:crouch?.82:i>=194?.89:.97)
     pen.translate(-X,-R)
     legs(pen,{...t,front:"M0 0",rear:"M0 0"},k,type)
    })
   })
   let z=ctx(extras),m=z.getImageData(0,0,240,190)
   for(let j=0;j<labels.length;j++){
     let o=4*j+3;if(!m.data[o])continue
     let x=j%240,y=Math.floor(j/240),near=Math.abs(x-hip)<(flat?45:profile?28:29)
     if(occlude(j)||(!labels[j]&&([36,38,39,40,44,43,64,65,187,186].includes(i)||!near||y<Y+3||k===1||k===2||g.pixels[o-3]>112||i===41||i===107)))m.data[o]=0
   }
   z.putImageData(m,0,0);d.drawImage(extras,0,0)
 }
 return tex
}

// Per-foot overrides are in final frame space. Sitting with crossed legs,
// a sole facing the viewer and a shoe in profile use distinct artwork.
const pairs={
  30:[[106,179,32,17,0,0],[132,177,24,16,0,2]],
  31:[[92,171,26,15,63,3]],32:[[100,173,26,16,64,3]],
  33:[[138,157,30,20,-44,4],[167,151,31,18,-65,4]],
  34:[[96,179,23,14,0,2],[146,178,25,14,0,2]],
  36:[[140,169,33,18,-76,4],[166,166,32,18,-69,4]],
  38:[[123,178,21,15,-14,2],[154,170,30,18,-70,4]],
  39:[[132,171,31,18,-73,4],[154,168,31,18,-66,4]],
  40:[[132,179,21,15,-15,2],[151,173,25,16,-53,4]],
  41:[],43:[[107,179,32,17,0,0],[132,179,23,16,0,2]],44:[[118,179,33,17,0,0]],
  64:[[94,176,14,14,-62,3]],65:[[97,181,12,11,-62,3]],
  93:[[107,179,29,16,0,0],[155,174,25,15,0,2]],94:[[91,157,29,16,95,3]],
  107:[[98,178,19,14,-61,3]],144:[[121,179,15,15,-10,2]],145:[[121,179,15,15,-10,2]],146:[[121,179,15,15,-10,2]],147:[[121,179,15,15,-10,2]],148:[[121,179,15,15,-10,2]],
  149:[[119,179,21,16,-12,2],[138,179,21,16,15,2]],186:[[91,181,12,11,86,3]],187:[[91,181,12,11,86,3]]
}
function anchorsFor(i,g){
 if(i in pairs)return pairs[i]
 let pair=feet[i]||[[-13,coords[i][12]-coords[i][6]+8,1,0,15,9],[13,coords[i][13]-coords[i][6]+8,1,0,15,9]]
 let pts=pair.map(([X,Y,C,S,W,H],j)=>{
   let x=120+X,y=coords[i][6]+Y
   let side=g.profile||i===77
   let below=between(i,194,209)||between(i,96,98)||[74,76].includes(i)&&j===1
   let view=g.flat?2:below?4:side?1:0,ang=Math.atan2(S,C)*180/Math.PI
   let w=g.flat?21:i>=192?27:side?31:29,h=g.flat?16:i>=192?16:18
   if(g.flat)ang=j?18:-17
   if(i===208)x=j?114:88
   if(i===70){x=j?133:113;w=23}
   if(i===74&&j===1)view=1
   if(i===115&&j===1)view=4
   let count=0,tx=0,ty=0
   for(let t=Math.max(Math.floor(y-11),g.y+1);t<=Math.min(189,y+11);t++)
   for(let a=x-16;a<=x+16;a++){
    let p=(t*240+a)*4,px=g.pixels,o=pair[1-j]
    if(px[p+3]<210||px[p]<144||px[p+1]<150||Math.abs(px[p]-px[p+2])>22)continue
    if((a-x)**2+(t-y)**2>(a-120-o[0])**2+(t-coords[i][6]-o[1])**2)continue
    tx+=a;ty+=t;count++
   }
   if(count>=7&&count<244){
    let off=side?4:g.flat?.6:1.45,z=below?2.1:0
    x+=bound(tx/count-x-off*C-z*S,-8,8)
    y+=bound(ty/count-y-off*S+z*C,-6,6)
   }
   if(view===0&&Math.abs(ang)>18)view=1
   let limit=189.4-(Math.abs(Math.cos(ang*Math.PI/180))*h*.52+Math.abs(Math.sin(ang*Math.PI/180))*w*.37)
   return [Math.round(x*2)/2,Math.min(Math.round(y*2)/2,limit),w,h,ang,view]
 })
 return pts
}
function kicks(i,g,k){
 let shoes=canvas(d=>{g.points.forEach((a,j)=>shoe(d,k,a,j))})
 let d=ctx(shoes),m=d.getImageData(0,0,240,190)
 for(let j=0;j<g.labels.length;j++)if(m.data[j*4+3]&&g.occlude(j))m.data[j*4+3]=0
 d.putImageData(m,0,0)
 return shoes
}
function supply(i,src){
 let n=approved.indexOf(i)
 if(n!==-1){
   let m=make(n)
   return m.slice(1,13).map(c=>{let d=ctx(c);if(poses[n].arms)cut(d,poses[n].arms);return c})
 }
 let g=geometry(i,src)
 g.points=anchorsFor(i,g)
 return Array.from({length:12},(_,id)=>id<8?cloth(i,g,id%4,id<4):kicks(i,g,id%4))
}

// A single transparent sheet per interchangeable garment. Only the body
// rectangle is stored. The original face, hands and background remain live.
const atlases=Array.from({length:12},()=>cvs(12*160,17*116))
let count=0
grid(i=>{
 const src=original(i),layers=supply(i,src)
 const pos=i<120?i:i-12,x=160*(pos%12),y=Math.floor(pos/12)*116
 layers.forEach((c,k)=>{
    const d=ctx(atlases[k])
    const y0=Math.max(74,coords[i][8]+16,coords[i][6]-38)
    d.drawImage(c,40,y0,160,190-y0,x,y+y0-74,160,190-y0)
 })
 let d=ctx(src),k=i%4
 for(let a of [k,k+4,k+8])d.drawImage(atlases[a],x,y,160,116,40,74,160,116)
 count++
 return src
})
if(count!==204)throw Error("Poses")
for(let k=0;k<12;k++)result['layer'+k]=url(atlases[k])
