import {readFileSync,writeFileSync} from 'node:fs'
import {pathToFileURL} from 'node:url'
import {execFileSync} from 'node:child_process'
const mock = `<script>
const small='iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M/wHwAF/gL+XmcZtQAAAABJRU5ErkJggg=='
let sentLook;
window.EduardaAndroid={scan(){},send(id,url,route,raw){
 let data=JSON.parse(raw);
 if(route==='dress')sentLook=data.look;
 window.reply(id,200,JSON.stringify({look:data.look||[10,2,3,0,5,0,0,0,0,0,0,0],avatar:small,pieces:small,wardrobeVersion:33,modular:true,full:true}))
}}
</script>`
const check=`<script>
(async()=>{
try{
 await connect('http://127.0.0.1:59899/#key='+'A'.repeat(48))
 document.querySelector('button[data-page="closet"]').click()
 function visible(id){
  const el=$(id);el.scrollIntoView({block:'center'});
  const r=el.getBoundingClientRect();
  if(r.width<=2 || r.left<0 || r.right>window.innerWidth+1 || !el.contains(document.elementFromPoint(r.left+r.width/2,r.top+r.height/2)))throw Error('controle '+id)
 }
 visible('zoom');$('zoom').click();visible('compare');$('compare').click();$('compare').click()
 visible('quickGlasses');$('quickGlasses').click()
 visible('mixY2k');$('mixY2k').click()
 for(const b of [...$('featured').children]){
   b.click();
   for(let n=0;n<3;n++){
     $('lines').children[n].click()
     for(let k=0;k<4;k++)$('items').children[k].click()
   }
 }
 if(document.documentElement.scrollWidth>window.innerWidth+1)throw Error('largura')
 visible('apply');await $('apply').onclick()
 if(!sentLook || sentLook.slice(0,6).join()!=='1,14,4,14,11,0'||sentLook[8]!==1)throw Error('combinação '+sentLook)
 window.parent.postMessage('PROVA painel OK '+innerWidth+'x'+innerHeight,'*')
}catch(e){window.parent.postMessage('EXCEPTION '+e.message,'*')}
})()
</script>`;
const html = readFileSync('Painel.html','utf8').replace('<script>',mock+'<script>').replace('</body>',check+'</body>')
writeFileSync('probe.html',html)
for (let [w,h] of [[360,780],[384,830],[412,910]]){
 writeFileSync('outer.html','<body><script>addEventListener("message",m=>{document.body.textContent=m.data})</script><iframe style="border:none;width:'+w+'px;height:'+h+'px" src="probe.html"></iframe></body>')
 const out=execFileSync('google-chrome',['--headless','--no-sandbox','--hide-scrollbars','--disable-gpu','--disable-background-networking','--no-first-run','--window-size=620,1110','--virtual-time-budget=1500','--dump-dom',pathToFileURL('outer.html').href],{encoding:'utf8',stdio:['ignore','pipe','pipe']})
 console.log(out.slice(-120))
 if(!out.includes('PROVA painel OK '+w+'x'))throw Error("layout "+w)
}