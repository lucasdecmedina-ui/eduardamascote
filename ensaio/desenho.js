const cvs=(w,h)=>{let c=document.createElement("canvas");c.width=w;c.height=h;return c}
const ctx=c=>c.getContext("2d",{willReadFrequently:true})
const base=(n)=>{let c=cvs(240,190),d=ctx(c),[i,x,y,w,h,l,t,b]=[[0,0,0,181,180,14,10,1],[0,181,185,181,176,11,14,1],[0,181,1095,181,164,19,26,1],[1,905,725,181,179,21,11,1],[2,768,256,256,256,-11,5,.76]][n];d.imageSmoothingQuality="high";d.drawImage(images[i],x,y,w,h,l,t,w*b,h*b);return c}
const bases=[0,1,2,3,4].map(base)
const url=(c,type="png",quality=.965)=>c.toDataURL("image/"+type,quality).split(",")[1]

const ink="#291927"
function path(d,p,c,s,w=1.25){const a=new Path2D(p);if(c){d.fillStyle=c;d.fill(a)}if(s){d.strokeStyle=s;d.lineWidth=w;d.stroke(a)}}
const line=(d,p,c=ink,w=1.1)=>path(d,p,null,c,w)
function inside(d,p,f){d.save();d.clip(new Path2D(p));f();d.restore()}
function pivot(d,x,y,rot,f){d.save();d.translate(x,y);d.rotate(rot*Math.PI/180);f();d.restore()}
function gradient(d,x,y,u,v,...p){const g=d.createLinearGradient(x,y,u,v);p.forEach((c,i)=>g.addColorStop(i/(p.length-1),c));return g}
function part(d,id,l,t,w,h,x,y,a,b){d.imageSmoothingQuality='high';d.drawImage(images[id],l,t,w,h,x,y,a,b)}
function cut(d,p,sz=0){d.save();d.globalCompositeOperation="destination-out";path(d,p,ink,sz?ink:null,sz);d.restore()}
function dot(d,x,y,r,c){d.fillStyle=c;d.beginPath();d.arc(x,y,r,0,Math.PI*2);d.fill()}
function star(d,x,y,r,c,w=.45){let p='';for(let n=0;n<10;n++){let a=n*Math.PI/5,t=r*(n%2?.48:1);p+=(n?' L':'M')+(x+Math.sin(a)*t)+' '+(y-Math.cos(a)*t)}path(d,p+' Z',c,ink,w)}

// Chibi coordinates are in the 240 x 190 space of the original character.
// Each set describes a distinct silhouette, foreground mask and shoe view.
const poses=[
{ // in place
body:"M106 113 Q110 109 114 109 Q120 115 125 112 Q132 112 134 120 Q138 126 134.7 133 L137 144 Q122 149 105 143 Q108 133 109 130Z",
neck:"M113 110 Q119 117 125 116 Q128 115 126 112",center:[123,129,0,29,26],
sleeves:[["M112 111 Q102 108 95.5 125 Q103 126 110 130 Q114 125 113 121","M95 124 Q103 125 111 130",96,115,112,126],["M128 111 Q138 113 141.5 126 L135 130 132 119","M135 130 L143 126",141,117,132,125]],
arms:"M96 125 Q104 126 109.6 130 L104 145 Q106 156 100 156 Q97 164 88 158 Q81 155 86 146 L89 144Z M139 128 Q143 135 146 145 Q152 155 141 161 L139 157 Q137 157 137 146 L135.4 133Z",
rear:"M120 144 L136 143 Q138 150 138 154 L142.7 172 Q132 177 119 174 L117 152Z",
front:"M105 141 Q116 145 125 145 L122 154 120 175 Q104 179 92 174 L95 162 101 151Z",
crease:"M107 151 Q111 152 111 155 M94 171 Q98 167 108 169 M96 173 L103 172 M122 155 L128 152 M132 168 Q138 167 142 169 M121 173 Q126 169 135 171",
belt:"M104 142 Q120 147 136.5 144",
skirt:"M104 142 Q120 147 136 144 Q138 151 146 160 Q145 162 139 162 Q134 166 129 164 Q122 167 116 165 Q110 166 105 164 Q98 165 94 162 L91 160 Q98 152 104 142Z",
seams:[[104,144,94,163],[109,146,104,164],[116,147,115,165],[124,147,129,165],[131,146,139,163]],
detail:[121,147,1],patches:[[104,158,-5],[133,161,7]],shoes:[[133.4,178,27,18,-1,0],[105.7,179,31,18,-2,0]]},
{ // stride
body:"M111 109 Q115 106 119 106 L126 110 Q135 117 131 127 L131 140 Q120 140 106 135Z",
neck:"M119 106 Q123 111 126 111",center:[131,124,10,16,24],
sleeves:[["M119 108 Q109 104 104 121 Q111 120 119 125 Q125 112 119 108Z","M104 120 Q112 119 120 124",105,114,121,120],["M125 111 Q135 116 134 126 L129 127 L126 118","M130 126 L137 126",134,120,129,123]],
arms:"M105.7 121 Q113 121 118 125 L114 137 Q117 144 110 149 Q105 153 98 146 Q94 140 100 135Z",
rear:"M101 135 Q108 137 121 139 L116 152 Q113 168 115 175 L84.8 179 Q87 168 92 157 L97 146Z",
front:"M106 136 L130 139 Q135 143 136 156 L141 160 Q132 167 115 177 Q113 161 110 158 L104 154",
crease:"M118 143 Q114 148 114 152 M118 168 Q125 160 134 160 M116 171 L121 167 M102 165 L111 167 M95 171 Q102 169 112 172",
belt:"M103 135 Q120 139 130 139",
skirt:"M100 134 Q114 137 131 139 Q133 147 141 154 L136 157 Q130 160 124 158 Q116 160 111 158 Q104 159 100 157 L88 156 Q94 148 100 134Z",
seams:[[100,138,90,156],[106,140,99,158],[113,141,111,158],[121,142,125,159],[127,142,136,157]],
detail:[128,141,9],patches:[[102,160,3],[126,152,-18]],shoes:[[99.5,177,32,18,11,1],[130,168,34,18,-36,1]]},
{ // seated cross-legged
body:"M101 131 L111 126 Q120 134 125 129 Q131 128 135 133 L136 151 124 161 L103 151Z",
neck:"M111 126 Q118 135 124 133 Q127 132 126 129",center:[121,145,0,28,24],
sleeves:[["M111 128 Q97 125 92 143 Q100 142 109 146 L111 138","M91 143 Q99 141 110 146",94,134,108,143],["M127 127 Q140 128 145 141 Q139 140 134 145 L131 136","M134 144 Q141 139 146 141",144,133,132,140]],
arms:"M94 142 Q102 142 108 146 Q111 151 122 155 Q128 161 122 168 Q115 174 105 164 Q87 158 94 142Z M135 144 Q138 140 144 141 Q155 152 142 161 Q138 172 129 169 Q122 165 127 157 Q135 152 135 144Z",
rear:"M118 155 L136 154 Q151 151 159 157 Q170 167 161 178 Q152 187 134 184 L119 174Z",
front:"M124 156 Q104 158 96 157 Q83 157 79 166 Q73 184 94 188 L112 187 126 178Z",
crease:"M88 161 Q94 160 99 163 M106 167 Q101 173 106 180 M82 178 Q91 185 101 182 M150 159 Q159 159 161 166 M150 169 Q153 173 154 178 M137 166 L142 174",
belt:"M101 157 Q121 152 145 156",
skirt:"M99 156 Q120 153 144 155 Q161 154 163 166 Q153 171 146 170 Q137 175 127 173 Q112 176 100 172 Q87 174 79 169 Q80 157 99 156Z",
seams:[[97,157,85,171],[104,157,100,173],[114,158,113,174],[129,157,131,174],[140,157,146,171],[147,158,159,169]],
detail:[124,157,0],patches:[[94,175,-16],[154,171,20]],shoes:[[139.6,178,21,16,19,2],[118.5,178.2,21,16,-19,2]]},
{ // knee back, arms high
body:"M103 108 L110 105 Q117 113 124 109 L129 106 Q138 115 135 126 L136 141 Q118 143 98 135 Q102 128 100 120Z",
neck:"M110 105 Q117 114 124 111 L125 108",center:[119,124,6,30,25],
sleeves:[["M109 106 L98 102 Q101 114 92 120 L101 122 106 118","M98 101 Q102 114 92 119",95,110,108,115],["M124 107 L137 101 Q141 106 141 113 L134 118 131 114","M137 101 L142 114",139,105,129,116]],
arms:"",
rear:"M109 136 L135.5 139 Q136 154 131 163 L128 178 Q113 181 101 176 L106 167 114 147Z",
front:"M99 134 Q110 139 120 140 L116 155 Q109 176 89 165 L83 161 87 141 93 141Z",
crease:"M106 141 Q102 148 108 150 M94 145 Q90 149 95 155 M100 161 Q109 162 111 157 M119 153 L129 151 M110 171 Q120 167 129 171 M111 174 L123 173",
belt:"M98 135 Q116 142 135 140",
skirt:"M97 134 Q115 141 135 139 Q136 147 142 157 L135 160 Q130 160 127 159 Q119 161 113 157 Q106 158 102 155 Q95 155 92 152 L83 148 Q90 143 97 134Z",
seams:[[97,137,87,150],[104,139,94,153],[111,142,103,156],[119,142,114,158],[127,143,128,160],[133,142,138,158]],
detail:[117,142,8],patches:[[104,153,27],[124,160,15]],shoes:[[114.5,179,31,17,4,0],[84,154,29,17,104,3]]},
{ // floating
body:"M103 101 L110 99 Q118 108 125 102 L130 101 L132 112 130 119 132 130 Q116 131 95 122 L101 111Z",
neck:"M110 99 Q118 109 124 106 L126 102",center:[116,116,12,28,22],
sleeves:[["M110 99 L98 98 Q101 107 96 113 L103 111 106 107","M98 97 Q101 108 96 113",97,101,109,105],["M125 101 L139 98 Q137 106 139 114 L131 114 130 108","M138 99 L139 115",139,106,131,109]],
arms:"",
rear:"M109 126 L132 129 Q135 139 124 155 L116 169 93 161 111 133Z",
front:"M96 121 Q107 126 115 127 Q113 136 109 142 L90 162 67 153 Q79 141 83 136Z",
crease:"M98 128 Q106 129 110 133 M74 148 Q81 147 89 153 M76 146 L83 147 M112 135 L124 135 M100 158 Q113 154 120 161 M110 156 L120 157",
belt:"M95 121 Q112 130 132 129",
skirt:"M95 121 Q111 129 132 129 L133 148 Q130 151 124 149 Q117 151 111 147 Q105 148 99 144 Q91 144 87 139 L78 135 Q88 128 95 121Z",
seams:[[95,124,81,137],[101,127,87,141],[109,130,99,145],[118,131,111,148],[125,132,124,150],[130,132,132,149]],
detail:[113,130,12],patches:[[92,138,31],[117,145,28]],shoes:[[104,168,26,17,31,4],[77,160,28,17,24,4]]}
]

const tees=[
 ['#b3386e','#f68cbb','#ffd0e2','#d95287','#c61d5a'],
 ['#180f20','#352333','#503a50','#29192b','#ef639b'],
 ['#4868b4','#90b6f9','#c1d8ff','#617dc2','#fff8fd'],
 ['#1f1721','#392633','#50323d','#2a1823','#1e141e']]
function tee(d,p,k,n){
 const [deep,mid,light,shadow,rib]=tees[k], [cx,cy,rot,w,h]=p.center
 function sleeve([s,ed,x,y,x2,y2]){
  path(d,s,gradient(d,x,y,x2,y2,shadow,light,mid,deep),ink,1.5)
  inside(d,s,()=>{line(d,ed,deep,8);line(d,ed,rib,6.4);line(d,ed,"#ffefe840",3)})
  line(d,ed,ink,1.2)
 }
 sleeve(p.sleeves[1])
 path(d,p.body,gradient(d,cx-w*.73,cy-3,cx+w*.59,cy,deep,mid,light,mid,shadow),ink,1.35)
 inside(d,p.body,()=>{
  pivot(d,cx,cy,rot,()=>{
   if(k<2){
    // Use the woven design on the swatch and feather its edges into the shirt.
    let tile=cvs(128,120),z=ctx(tile)
    const rect=k?[469,157,163,129]:[127,156,145,140]
    part(z,3,...rect,0,0,128,120)
    z.globalCompositeOperation='destination-in'
    z.fillStyle=gradient(z,0,0,128,0,'#0000','#000','#000','#000','#000','#000','#000','#0000')
    z.fillRect(0,0,128,120)
    z.fillStyle=gradient(z,0,0,0,120,'#0000','#000','#000','#000','#000','#000','#000','#0000')
    z.fillRect(0,0,128,120)
    d.imageSmoothingQuality='high';d.drawImage(tile,-w*.52,-h*.48,w*1.04,h*.98)
    if(k===0){for(let [a,b] of [[-10,-6],[9.5,7],[8.3,-7]]){line(d,'M'+a+' '+(b-1.6)+'v3.2 M'+(a-1.4)+' '+b+'h2.8','#fffcfc',.85)}}
   }else if(k===3){
     for(let y of [-8,2]){d.fillStyle=gradient(d,-23,0,18,0,"#5d142c","#d82e40","#b31b34","#722034");d.fillRect(-30,y,60,5.2)}
     path(d,"M8 -6 C3 -10 7 -14 9 -11 C12 -14 15 -10 8 -6Z","#fa4853",ink,.8)
   }else{
     path(d,"M-2 -10 L-1 0 3 0 3 -11Z","#91b6ef","#52669d",.8)
     dot(d,.5,-3,1.3,'#565584');dot(d,.4,-3.2,.86,'#fff8ed')
   }
   line(d,"M-22 3 Q-16 7 -7 7 M18 6 L12 8 M-16 10 Q-11 11 -9 10",deep+"75",1.3)
   line(d,"M-13 9 L-7 9 M9 10 L13 9","#fff4ee66",.8)
   path(d,"M-25 -20H25V-14 Q4 -8 -9 -12Z","#2c162449")
  })
 })
 if(n!==1)sleeve(p.sleeves[0])
 line(d,p.neck,ink,3.2);line(d,p.neck,rib,1.75)
 if(k===2)pivot(d,cx-1,cy-h*.49,rot,()=>{
   if(n===1) path(d,"M-12 -4 L-6 -2 1 1 -5 5Z","#fffbff","#4a4160",1)
   else{
     path(d,"M-11 -7 L-8 -7 Q-5 -3 1 -1 L-6 3Z M1 -1 Q5 -1 6 -6 L9 -5 8 3Z","#fff6f7","#4a4160",1)
     line(d,"M-9 -4 L-6 1 0 -1","#ccbcd7",.8)
   }
 })
 if(n===1)sleeve(p.sleeves[0])
}

function legs(d,p,k,n){
 let mini=k===0||k===3
 const [deep,mid,light,stitch]=[
 ["#170f1e","#382739","#524057","#ffedde"],
 ["#20172e","#40405b","#686a8c","#c4a5a3"],
 ["#2e4167","#799bca","#aec5e4","#ffe1b5"],
 ["#734956","#e7cdd9","#fff6f2","#9f7993"]][k]
 const widths=[[[120,142],[91,124]],[[88,117],[104,138]],[[125,165],[78,124]],[[103,134],[86,119]],[[94,135],[66,114]]][n]
 for(let j=0;j<2;j++){
  let [l,r]=widths[j],s=j?p.front:p.rear
  const [cx,cy,a]=p.patches[1-j]
  const g=gradient(d,l,cy-4,r,cy+4,deep,mid,light,mid,deep)
  path(d,s,g,ink,1.65)
  inside(d,s,()=>{
   if(!mini){
     d.save();d.globalAlpha=.24;d.globalCompositeOperation='soft-light'
     part(d,3,k===2?800:475,464,89,226,l-6,123,r-l+14,65)
     d.restore()
     line(d,p.crease,deep+"aa",1.5)
     d.save();d.translate(0,1.3);line(d,p.crease,light+"ab",.8);d.restore()
     pivot(d,cx,cy,a,()=>{
       if(k===2){
         star(d,0,0,j?5.5:4.6,'#fff0db',.95)
         dot(d,-.9,-1,1,"#fff")
       }else{
         path(d,"M-6 -5 L6 -4 5 5 1 7 -7 5Z",mid,deep,1.15)
         path(d,"M-7 -6 L6 -5 6 -2 0 0 -7 -2Z",light,deep,1.1)
         line(d,"M-5 -1 L-5 4 3 5",stitch,.6);dot(d,0,-2.8,1.4,deep);dot(d,0,-3,1,"#fff7e3")
       }
     })
   }else{
     pivot(d,cx,cy,a,()=>{
       for(let x=-14;x<15;x+=3)line(d,'M'+x+' -15v34',deep+"26",.8)
       if(n!==2)line(d,'M-25 2 Q-6 6 24 2',deep+"55",1.4)
       if(n!==2)line(d,'M-25 1 Q-6 5 24 1',k===3?'#fffefa':'#f5dceb',1.3)
     })
   }
  })
 }
 // Waist and skirt are different for a seated character, a kick and a stride.
 if(mini){
  const red=k===3
  let [bx,by,ang]=p.detail
  path(d,p.skirt,gradient(d,bx-33,by-2,bx+24,by+7,...(red?['#55182c','#a51f37','#e04454','#9d2539','#da394e']:['#140f1e','#483143','#654c60','#372738','#50354d'])),ink,1.5)
  inside(d,p.skirt,()=>{
   if(red){
    pivot(d,bx,by,ang,()=>{
     for(let y=-1;y<21;y+=8){
      let lineY="M-50 "+(y-4)+" Q0 "+(y+3)+" 50 "+(y-3)
      line(d,lineY,"#320d27a8",3.2);d.save();d.translate(0,2.8);line(d,lineY,"#ffbbac",.8);d.restore()
     }
    })
   }
   for(let [x,y,u,v] of p.seams){
    let s='M'+x+' '+y+'L'+u+' '+v
    line(d,s,red?"#471226b5":"#1f1322",red?4:2.2)
    d.save();d.translate(2,0);line(d,s,red?"#ffb299":"#9e8499",.8);d.restore()
    path(d,s+"l-5 -1Z","#1807184a")
   }
   d.save();d.translate(0,-2);line(d,p.skirt,red?'#f6847b':'#97869e',.8);d.restore()
  })
 }
 d.save();d.translate(0,1.2)
 line(d,p.belt,ink,mini?6:5)
 line(d,p.belt,mini?"#342336":mid,mini?3.7:3)
 d.translate(0,-1);line(d,p.belt,mini?"#816178":stitch,.65)
 d.restore()
 pivot(d,...p.detail,()=>{
  if(mini){
   if(k===0){
    d.save();if(n===1)d.scale(-.8,1);if(n===4)d.scale(.81,1)
    line(d,'M6 -1 Q12 9 18 3','#211220',1.9)
    for(let t=0;t<=1;t+=.105) dot(d,6+t*12,-1+20*t-16*t*t,.85,'#f9e9da');d.restore()
   }
   d.translate(k===3&&n!==1?6:0,0)
   path(d,"M-4 -2.5h8v5h-8Z","#2b1930","#f8dfce",1.3)
   line(d,"M-5 0h3","#fff3ea",.88);dot(d,-9,0,.86,'#ffdfc3')
  }else{
   dot(d,0,0,1.7,ink);dot(d,0,-.4,1.1,'#fff0d8')
   line(d,"M-2 2 V6 Q1 6 1 3 M-14 1 Q-12 5 -7 4 M6 4 Q10 4 12 2",stitch,.72)
   line(d,"M-7 -2v4 M6 -2v4",deep,2)
  }
 })
}

function shoe(d,k,[x,y,w,h,rot,view],j){
 pivot(d,x,y,rot,()=>{
  // local shoe space centered on its own ankle, including the visible underside
  d.scale(w/30,h/18)
  const boot=k===1,bow=k===3,pink=k===2
  const color=['#403041','#382431','#ed75a0','#341e2b'][k]
  const light=['#625264','#695069','#ffbfd8','#785062'][k]
  const sole=boot||bow?'#251626':'#fff0e6',lace=boot?'#ff5897':'#fff7ef'
  if(view===2){
   const rect=[[40,827,155,208],[393,775,150,264],[734,823,163,217],[1095,808,155,226]][k]
   let height=boot?24:bow?22:20
   path(d,"M-13 -6 Q0 -11 13 -6 Q18 9 0 10 Q-18 10 -13 -6Z",color,ink,.8)
   part(d,3,...rect,-15,10-height,30,height)
   line(d,"M-12 6 Q-5 10 6 8",ink,.85)
   return
  }
  if(view===4){
   const a=boot?-15:-10
   path(d,'M-14 3 Q-16 -6 -12 '+a+' Q0 '+(a-1)+' 12 '+a+' Q16 -6 14 4 Q0 11 -14 4Z',gradient(d,-14,0,14,0,color,light,color),ink,1.45)
   if(!bow){
     for(let y0=a+2;y0<=-5;y0+=3){
       line(d,'M-6 '+y0+'l12 1.6 M6 '+y0+'l-12 1.6',lace,1.1)
     }
   }else{
     line(d,"M-13 -9 Q0 -6 12 -9","#fff2f7",2.6)
     path(d,'M0 -5 L-6 -8V-2L0 -4 6 -2V-8Z','#f1253e',ink,.8)
   }
   if(!bow&&!boot)path(d,'M-12 1 Q-8 -5 0 -4 Q9 -4 13 2Z',gradient(d,0,-3,0,2,"#fffaf5","#cbaeb3"),ink,.85)
   const s='M-14 2 Q-9 -2 0 -1 Q11 -1 14 3 C16 12 -16 12 -14 2Z'
   line(d,s,ink,3.3);path(d,s,"#3d2a32",sole,1.45)
   line(d,'M-10 3 Q-1 1 9 4 M-8 5 Q0 3 6 6','#796369',.82)
   return
  }
  if(view===1||view===3){
   if(view===3)d.scale(1,1.095)
   const a=boot?-13:-8
   let s='M-14 5 Q-17 -2 -12 '+a+' Q-8 '+(a+1)+' 1 '+a+' Q6 -4 10 -3 Q17 -1 15 6 Q4 10 -14 6Z'
   path(d,s,gradient(d,-14,-6,10,5,color,light,color),ink,1.7)
   if(bow){
    line(d,"M-13 -8 Q-8 -6 2 -7 L6 -3","#fff4f9",3.2)
    path(d,"M3 -4 L-2 -7 -3 -2 3 -3 8 -1 8 -6Z","#ed2941",ink,.9)
    dot(d,9,1,1.2,"#fff8e6")
   }else{
    line(d,'M-12 -4 Q-10 3 -4 4 M-12 -6 L-5 -5',light,1.25)
    for(let i=0;i<(boot?4:3);i++){let x0=-4+2.3*i,y0=a+2.4+2.2*i
     dot(d,x0,y0,1.35,ink);line(d,'M'+x0+' '+y0+'l5 -1.5',lace,1.5)}
    if(!boot)path(d,'M5 4 Q5 -3 10 -2 Q15 -1 15 4Z',sole,ink,.7)
    if(pink)star(d,-8,0,3.3,"#fff1f5",.7)
   }
   path(d,'M-15 2 Q0 6 15 2 Q17 8 9 8 Q-13 11 -15 6Z',sole,ink,1.45)
   line(d,"M-14 4 Q0 8 14 4",boot||bow?light:color,.85)
   if(boot)for(let x=-12;x<14;x+=4)line(d,"M"+x+" 8v-2",ink,1.2)
   return
  }
  // Front view uses the exact shoe artwork of the swatch.
  const rect=[[40,827,155,208],[393,775,150,264],[734,823,163,217],[1095,808,155,226]][k]
  const height=boot?27:bow?23:20
  const shoeWidth=31
  path(d,'M-12 -8 Q0 -13 12 -8 L14 4 Q11 10 0 9 Q-13 10 -14 5Z',color,ink,1)
  part(d,3,...rect,-shoeWidth/2,10-height,shoeWidth,height)
 })
}
function baseBody(n){
 let p=poses[n],c=cvs(240,190),d=ctx(c)
 d.drawImage(bases[n],0,0)
 // Remove the original clothes where the replacement sprites meet.
 for(let pathData of [p.body,p.rear,p.front,...p.sleeves.map(s=>s[0])])cut(d,pathData)
 for(let [x,y,w,h,r] of p.shoes)pivot(d,x,y,r,()=>{d.scale(w/30,h/18);cut(d,'M-15 2 Q-16 -10 -5 -10 L9 -9 Q18 -8 15 4 Q12 12 -7 10 Q-16 9 -15 2Z',1)})
 // Close the hair volume behind the lifted heel. Its outline must survive
 // swapping a flat sneaker for a taller boot.
 d.save();d.globalCompositeOperation="destination-over"
 if(n===3)path(d,"M79 137 L94 142 98 168 Q79 176 69 163 67 150 79 137Z",gradient(d,70,150,92,154,"#53322b","#36201f","#563730","#392022"))
 if(n===0)path(d,"M89 165 L146 164 146.5 171.5 Q127 175 120 180 L91 178Z","#372127")
 if(n===1)path(d,"M105 156L130 155 114 178Z","#291c2a")
 if(n===2)path(d,"M105 167 L147 167 141 184 128 185 117 187Z","#2e1c2b")
 d.restore()
 return c
}
function layer(n,f){
 const c=cvs(240,190),d=ctx(c);d.lineCap='round';d.lineJoin='round';d.imageSmoothingQuality='high';f(d,poses[n]);return c
}
function make(n){
 let layers=[baseBody(n)]
 for(let k=0;k<4;k++)layers.push(layer(n,(d,p)=>tee(d,p,k,n)))
 for(let k=0;k<4;k++)layers.push(layer(n,(d,p)=>legs(d,p,k,n)))
 for(let k=0;k<4;k++)layers.push(layer(n,(d,p)=>p.shoes.forEach((shoeData,j)=>shoe(d,k,shoeData,j))))
 layers.push(layer(n,(d,p)=>{if(p.arms)inside(d,p.arms,()=>d.drawImage(bases[n],0,0))}))
 return layers
}
const outfits=bases.map((_,n)=>make(n))
function dress(n,a,b,c){
 let canv=cvs(240,190),d=ctx(canv)
 for(let i of [0,1+a,5+b,9+c,13])d.drawImage(outfits[n][i],0,0)
 return canv
}

function canopy(d){
 d.save();d.lineCap='round'
 for(let p of ["M42 47 L83 148","M191 46 L155 149"]){line(d,p,"#67432d",2.1);line(d,p,"#e7b47b",.95)}
 d.translate(16,1);d.scale(2.53,2.38)
 for(let [c,p] of [["#193D34","M0,21 Q12,21 20,11 Q40,-6 66,9 L81,18 L74,21 L70,20 L67,24 L57,23 L52,26 L45,25 L41,28 L34,25 L28,27 L24,24 L17,25 L13,22 L5,23 Z"],["#448948","M6,21 Q12,20 21,12 Q42,-4 65,10 L78,18 L73,19 L69,18 L66,22 L56,21 L52,24 L44,23 L41,26 L34,23 L28,25 L24,22 L17,23 L13,20 Z"],["#83C858","M11,20 Q31,-1 52,6 Q66,8 78,18 Q49,8 11,20 Z"],["#BEE673","M14,19 Q29,3 48,6 L33,10 L26,14 Z M46,7 L56,7 L65,12 Z"],["#61B44C","M18,19 L33,15 L24,21 Z M28,22 L42,13 L39,24 Z M46,14 L60,15 L62,21 L54,19 L47,21 Z"],["#286643","M5,21 Q34,7 72,16 Q41,10 5,23 Z M19,17 L35,18 L29,16 Z M38,14 L31,21 L42,13 Z M49,13 L56,21 L52,13 Z M59,14 L67,19 L62,13 Z"],["#E1F991","M6,21 Q35,8 72,16 Q37,10 6,22 Z M23,15 L30,8 L26,15 Z M38,13 L44,6 L41,13 Z M54,13 L51,8 L57,13 Z"],["#FCFFDD","M33,9 h3 v2 h-3 Z M59,10 h2 v2 h-2 Z"]])path(d,p,c)
 d.restore()
}
function show(d,n,a,b,c){
 if(n===4)canopy(d)
 d.drawImage(dress(n,a,b,c),0,n===4?62:58)
}

function checkLayers(){
 let stats=[]
 for(let n=0;n<5;n++){
 let ref=ctx(bases[n]).getImageData(0,0,240,190).data, missing=new Set(), trims=[],samples=0,similar=0,min=1e8
 for(let a=0;a<4;a++)for(let b=0;b<4;b++)for(let c=0;c<4;c++){
   let pix=ctx(dress(n,a,b,c)).getImageData(0,0,240,190).data
   let edge=0,loss=0;for(let y=0;y<190;y++)for(let x=0;x<240;x++){
    let idx=(x+y*240)*4
    if(y<96&&ref[idx+3]===255&&([0,1,2,3].some(i=>ref[idx+i]!==pix[idx+i])))throw Error("Cabeça mudou "+n)
    if(y===189&&pix[idx+3]>140)edge++
    if(ref[idx+3]>230&&pix[idx+3]<120){missing.add(x+"-"+y);loss++}
   }
   samples++;if(a===b&&b===c)trims.push([edge,loss])
 }
 stats.push({n,samples,trims,loss:missing.size,ex:[...missing].slice(0,25)})
 }
 return stats
}// Pre-bake this trial only. Sprites are independently selectable at runtime.
const atlas=cvs(1200,15*190)
for(let n=0;n<5;n++)for(let i=0;i<15;i++)ctx(atlas).drawImage(i===14?bases[n]:outfits[n][i],240*n,190*i)
const ic=cvs(4*176,3*176)
const icons=[
 [42,90,316,265],[393,89,316,268],[739,79,325,273],[1093,92,315,263],
 [20,447,353,230],[392,386,314,363],[732,383,337,370],[1069,448,357,227],
 [30,813,329,233],[387,769,315,278],[730,809,342,236],[1080,801,339,239]]
icons.forEach(([l,t,w,h],i)=>{const s=166/Math.max(w,h);part(ctx(ic),3,l,t,w,h,176*(i%4)+88-w*s/2,176*Math.floor(i/4)+88-h*s/2,w*s,h*s)})
const leaf=cvs(240,252);canopy(ctx(leaf))
const stats=checkLayers()
const result={sprites:url(atlas),icons:url(ic,"webp",.96),canopy:url(leaf),stats:btoa(JSON.stringify(stats))}
function chart(){
const sheet=cvs(1320,1292),d=ctx(sheet)
const rect=(x,y,w,h,r,c)=>{d.beginPath();d.roundRect(x,y,w,h,r);d.fillStyle=c;d.fill()}
const words=(s,x,y,size,color,weight=700,align="left")=>{d.font=weight+" "+size+"px Arial, sans-serif";d.fillStyle=color;d.textAlign=align;d.fillText(s,x,y)}
const hrt=(x,y,r,c)=>{let rows=["0110110","1111111","1111111","0111110","0011100","0001000"];d.fillStyle=c;rows.forEach((s,j)=>[...s].forEach((v,i)=>{if(+v)d.fillRect(x+r*i,y+r*j,r,r)}))}
rect(0,0,1320,1292,0,"#fff9f2")
hrt(34,46,6,"#d44773")
words("Provador da Eduarda",94,81,46,"#43273c")
words("COLEÇÃO Y2K   /   01",1286,71,18,"#914264",700,"right")
for(let i=0;i<5;i++)words(['Parada','Andando','Sentada','Dançando','Na folhinha'][i],222+214*i+101,143,19,"#694960",700,"center")
for(let j=0;j<4;j++){
 let top=166+275*j,cs=['#fbe6ec','#eee7f8','#e4f2fc','#fce7df'],acc=['#a12455','#5f4186','#22557c','#a73544']
 rect(30,top,1260,264,20,cs[j])
 rect(224,top+13,1,238,0,"#42213326")
 words('0'+(j+1),60,top+51,18,acc[j]);words(['Estrela pop','Borboleta','Céu azul','Cereja'][j],60,top+84,26,"#392233")
 d.drawImage(ic,176*j,0,176,176,52,top+100,76,76)
 d.drawImage(ic,176*j,176,176,176,125,top+100,76,76)
 d.drawImage(ic,176*j,352,176,176,87,top+159,76,76)
 for(let i=0;i<5;i++){
   d.save();d.translate(220+i*211-12,top+4)
   if(i!==4){d.fillStyle="#3a163721";d.beginPath();d.ellipse(120,245,i===2?61:39,5,0,0,7);d.fill()}
   show(d,i,j,j,j);d.restore()
 }
}
return url(sheet,'jpeg',.98)
}
result.chart=chart()
