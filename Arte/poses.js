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
grid(original)