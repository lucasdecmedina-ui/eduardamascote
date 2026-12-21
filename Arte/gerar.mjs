import {execFileSync} from "node:child_process"
import {readFileSync as read, writeFileSync as save, unlinkSync} from "node:fs"
import {pathToFileURL} from "node:url"
const send=(id,str)=>{for(let i=0;i<str.length;i+=4000) console.log("p_"+id+"="+str.slice(i,i+4000))}
function chrome(html,w=1100,h=940){
 const page='.eduarda-'+process.pid+'.html'
 save(page,html,{flag:'wx'})
 let all
 try { all=execFileSync('google-chrome',['--headless','--disable-dev-shm-usage','--disable-gpu','--disable-background-networking','--no-first-run','--allow-file-access-from-files','--window-size='+w+','+h,'--virtual-time-budget=15000','--dump-dom',pathToFileURL(page).href],{encoding:'utf8',maxBuffer:64e6,stdio:['ignore','pipe','pipe']})
 } finally { unlinkSync(page) }
 const packet=all.split('<body data-ok="yes">')[1]?.split('</body>')[0]
 if(!packet)throw Error(all.slice(-350))
 return JSON.parse(packet)
}
const coords=[...read("Poses.cs","utf8").matchAll(/new\(([\d.,-]+)\),\s*\/\/ (\d+)/g)].map(m=>m[1].split(',').map(Number))
const feet=Object.fromEntries([...read("Wardrobe.cs","utf8").matchAll(/(\d+) => \(new Foot\(([^)]+)\),new Foot\(([^)]+)\)/g)].map(m=>[m[1],[m[2].split(',').map(Number),m[3].split(',').map(Number)]]))
if(coords.length!==216||!feet[201])throw Error("coordenadas")
const template="const coords="+JSON.stringify(coords)+",feet="+JSON.stringify(feet)+";\n"+read("Arte/modelos.js","utf8")+"\n"+read("Arte/poses.js","utf8")
new Function("images",template)
const data=chrome(`<!DOCTYPE html><meta charset="utf-8"><body><script>
(async()=>{try{
const images=await Promise.all(["Cartelas/Movimentos.png","Cartelas/Brincadeiras.png","Cartelas/Pouso.png","Cartelas/Modular.png","Cartelas/Reacoes.png","Cartelas/Cotidiano.png"].map(src=>new Promise((resolve,reject)=>{let img=new Image();img.onload=()=>resolve(img);img.onerror=()=>reject(Error(src));img.src=src})))
${template}
document.body.setAttribute('data-ok','yes');document.body.textContent=JSON.stringify(result)
}catch(e){document.body.textContent='EXCEPTION '+e.stack}})()
</script>`)

const prova=process.argv.includes("--prova")
for(const [k,v] of Object.entries(data)){
 if(k.startsWith("layer")){
   const dest='Cartelas/Y2K-'+k.slice(5).padStart(2,'0')+'.png'
   save(dest,Buffer.from(v,'base64'))
   console.log("PROVA "+dest+" "+v.length)
 }else if(prova)send(k,v)
}
