const cvs=(w,h)=>{let c=document.createElement("canvas");c.width=w;c.height=h;return c}
const ctx=c=>c.getContext("2d",{willReadFrequently:true})
const base=(n)=>{let c=cvs(240,190),d=ctx(c),[i,x,y,w,h,l,t,b]=[[0,0,0,181,180,14,10,1],[0,181,185,181,176,11,14,1],[0,181,1095,181,164,19,26,1],[1,905,725,181,179,21,11,1],[2,768,256,256,256,-11,5,.76]][n];d.imageSmoothingQuality="high";d.drawImage(images[i],x,y,w,h,l,t,w*b,h*b);return c}
const bases=[0,1,2,3,4].map(base)
const url=(c,type="png",quality=.965)=>c.toDataURL("image/"+type,quality).split(",")[1]
let result={}
for(let i=0;i<5;i++){
let sheet=cvs(780,588),d=ctx(sheet);d.fillStyle='#eee8f8';d.fillRect(0,0,780,588);d.imageSmoothingEnabled=false
d.drawImage(bases[i],55,95,130,98,0,0,780,588)
d.font='12px sans-serif'
for(let x=0;x<130;x+=5)for(let y=0;y<98;y+=5){
let a=x+55,b=y+95;d.fillStyle='#00ffcc50';d.fillRect(x*6,y*6,1,30);d.fillRect(x*6,y*6,30,1)
if(b%10===0&&x===0||a%10===0&&y===0){d.fillStyle='#000';d.fillText(x===0?b:a,x*6+1,y*6+12)}
}
result['p'+i]=url(sheet)
}