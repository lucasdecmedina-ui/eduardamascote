import {execFileSync} from "node:child_process"
import {readFileSync as read, writeFileSync as save} from "node:fs"
import {pathToFileURL} from "node:url"
const send=(id,str)=>{for(let i=0;i<str.length;i+=4000) console.log("p_"+id+"="+str.slice(i,i+4000))}
function chrome(html,w=1100,h=940){
 save("banca.html",html)
 const all=execFileSync('google-chrome',['--headless','--no-sandbox','--disable-dev-shm-usage','--disable-gpu','--disable-background-networking','--no-first-run','--allow-file-access-from-files','--window-size='+w+','+h,'--virtual-time-budget=15000','--dump-dom',pathToFileURL('banca.html').href],{encoding:'utf8',maxBuffer:32e6,stdio:['ignore','pipe','pipe']})
 const packet=all.split('<body data-ok="yes">')[1]?.split('</body>')[0]
 if(!packet)throw Error(all.slice(-350))
 return JSON.parse(packet)
}
const template=read("ensaio/desenho.js","utf8")
new Function("images",template)
const data=chrome(`<!DOCTYPE html><meta charset="utf-8"><body><script>
(async()=>{try{
const images=await Promise.all(["Cartelas/Movimentos.png","Cartelas/Brincadeiras.png","Cartelas/Pouso.png","ensaio/pecas.png"].map(src=>new Promise((resolve,reject)=>{let img=new Image();img.onload=()=>resolve(img);img.onerror=()=>reject(Error(src));img.src=src})))
${template}
document.body.setAttribute('data-ok','yes');document.body.textContent=JSON.stringify(result)
}catch(e){document.body.textContent='EXCEPTION '+e.stack}})()
</script>`)
for(let k of ["chart","sprites","stats"])send(k,data[k])
const proof=JSON.parse(Buffer.from(data.stats,"base64").toString("utf8"))
if(proof.length!==5||proof.some(p=>p.samples!==64||p.loss>12||p.trims.some(([cut])=>cut)))throw Error("Revisar contornos")
console.log("PROVA 320 combinações processadas nas cinco poses sem recorte dos pés ou mudança no alto do rosto.")
const page=read('ensaio/Provador.template.html','utf8').replace('__ATLAS__',data.sprites).replace('__CLOTH__',data.icons).replace('__LEAF__',data.canopy)
save("Provador-Eduarda.html",page)
save("Looks-Eduarda.jpg",Buffer.from(data.chart,"base64"))
const sim=`
 const assert=(good,what)=>{if(!good)throw Error(what)}
 assert(atlas.width===1200&&atlas.height===2850&&leaf.width===240&&swatch.width===704,'cartelas')
 const click=(row,i)=>$(row).children[i].click()
 const fits=()=>{assert(document.documentElement.scrollWidth<=innerWidth+1,'largura');assert([...document.querySelectorAll('button')].every(b=>b.scrollWidth<=b.offsetWidth+1),'texto recortado')}
 fits()
 const signatures=new Set()
 for(let i=0;i<4;i++){
 click("items",i);assert(look.every(x=>x===i),'look')
 for(let k=0;k<5;k++){
 click('poses',k);assert(pose===k,'pose')
 let id=model(k).toDataURL();assert(!signatures.has(id),'pose repetida');signatures.add(id)
 }
 }
 for(let j=1;j<4;j++){click("tabs",j);for(let k=3;k>=0;k--){let before=look.slice();click('items',k)
 assert(look.every((v,n)=>n===j-1?v===k:v===before[n]),'categoria errada')
 fits()
 }}
 click('tabs',1);click("items",1);click('tabs',2);click('items',2)
 click('tabs',3);click('items',3)
 assert(look.join('')==='123','mistura')
 $('zoom').click();$('original').click();assert(plain&&zoom,'zoom')
 $('original').click();$('zoom').click();assert(!plain&&!zoom&&look.join('')==='123','retorno')
 $('mix').click();assert(look.join('')!=='123','misturar')
 const res={width:innerWidth,height:document.body.scrollHeight,views:signatures.size}
 document.body.setAttribute("data-ok","yes");document.body.textContent=JSON.stringify(res)`
for(let [width,height] of [[1250,940],[390,860],[320,840]]){
 const s=page.replace('/* TESTE */',sim).replace('document.body.setAttribute("data-ok","yes");document.body.textContent=JSON.stringify(res)',"parent.postMessage(res,'*')").replace("document.body.textContent='Não foi possível abrir o provador. '+e.message","parent.postMessage({error:e.message},'*')")
 save("sandbox.html",s)
 const wrap='<body><script>addEventListener("message",e=>{document.body.setAttribute("data-ok","yes");document.body.textContent=JSON.stringify(e.data)})</script><iframe style="border:0;width:'+width+'px;height:'+height+'px" src="sandbox.html"></iframe>'
 let result=chrome(wrap,Math.max(720,width+20),height+50)
 console.log('PROVA '+JSON.stringify(result));if(result.width!==width||result.views!==20)throw Error(JSON.stringify(result))
}
execFileSync("zip",['-q','-9','Provador-Eduarda.zip','Provador-Eduarda.html','Looks-Eduarda.jpg'])
execFileSync("unzip",['-tq','Provador-Eduarda.zip'])
console.log("PROVA ZIP "+read("Provador-Eduarda.zip").length+" bytes")
save('prova.html',page)
const snap=(w,h,key)=>{
 execFileSync('google-chrome',['--headless','--no-sandbox','--disable-dev-shm-usage','--disable-gpu','--disable-background-networking','--hide-scrollbars','--no-first-run','--allow-file-access-from-files','--window-size='+w+','+h,'--virtual-time-budget=15000','--screenshot='+key+'.png',pathToFileURL('prova.html').href],{stdio:'ignore'})
 send(key,read(key+'.png').toString('base64'))
}
snap(1040,904,'desk')
snap(390,870,'phone')
save('prova.html',page.replace('/* TESTE */',"$('tabs').children[2].click();$('items').children[2].click();$('poses').children[4].click()"))
snap(360,840,'mix')
send('zip',read("Provador-Eduarda.zip").toString('base64'))
