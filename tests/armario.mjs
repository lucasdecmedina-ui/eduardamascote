// Execute with node tests/armario.mjs from the repository root.
// Exercise the same code embedded in the APK, with no network or device storage.
import {readFileSync} from "node:fs";
const files=new Map();
function load(path){
    if (!files.has(path)) files.set(path,readFileSync(path,"utf8"));
    return files.get(path);
}
const test=async ()=>{
const list={},data={looks:JSON.stringify([[0,2,4,0,0,1,0,0,0,2]])},timers=new Map(),sent=[];let tid=0;
function el(id){return {id,hidden:false,value:"",textContent:"",style:{},classList:{remove(){},add(){},toggle(){}},children:[],append(...nodes){this.children.push(...nodes)},setAttribute(){},replaceChildren(){this.children=[]}}}
const doc={getElementById:id=>list[id]??(list[id]=el(id)),querySelectorAll:()=>[],createElement:el,createTextNode:t=>t};
const localStorage={getItem:k=>data[k],setItem:(k,v)=>data[k]=v}; const win={scrollTo(){},EduardaAndroid:{scan(){},send(id,url,route,raw){let v=JSON.parse(raw);sent.push([route,v]);win.reply(id,200,JSON.stringify({look:v.look||Array(12).fill(0),avatar:"test",full:true,wardrobeVersion:33,modular:true,pieces:"dGVzdA=="}))}}};
const js=load("Painel.html").split("<script>")[1].split("</script>")[0];
const run=Function('window','document','localStorage','setTimeout','clearTimeout',js+';return {tab,send,connect,choose,actions,wardrobe,groups,limits,getLook:()=>look,getFavorites:()=>favorites};');
let api=run(win,doc,localStorage,(f,d)=>{timers.set(++tid,[f,d]);return tid},i=>timers.delete(i));
await api.connect("http://192.168.1.12:59899/#key="+"a".repeat(48));api.tab('actions');
for(const a of api.actions.flatMap(v=>v[1]))await api.send(a[0]);
api.tab('closet');
if(api.getFavorites()[0].length!==12||api.getFavorites()[0][9]!==0)throw Error("migration");
const click=(id,index)=>list[id].children[index].onclick();
for(let i=0;i<4;i++){
 click("featured",i);const v=api.getLook();if(v[0]!==[10,11,6,1][i]||v[2]!==[3,8,6,4][i]||v[4]!==[5,2,3,11][i])throw Error("featured");
}
list.quickGlasses.onclick();if(api.getLook()[8]!==1)throw Error('por oculos');
click("featured",0);list.quickGlasses.onclick();click("featured",1);
if(api.getLook()[8]!==0)throw Error('tirar oculos');
const combos=new Set();
click('category',6);
for(let a=0;a<4;a++)for(let b=0;b<4;b++)for(let c=0;c<4;c++){
 for(const [j,k] of [a,b,c].entries()){click('lines',j);click('items',k)}
 await list.apply.onclick();
 const [route,{look:v}]=sent.at(-1);
 if(route!=='dress'||v[0]!==[10,11,6,1][a]||v[2]!==[3,8,6,4][b]||v[4]!==[5,2,3,11][c])throw Error('Y2K mix');
 combos.add([v[0],v[2],v[4]].join());
}
if(combos.size!==64)throw Error('Y2K duplicates');
list.mixY2k.onclick();
const before=api.getLook().join();
list.zoom.onclick();list.compare.onclick();
for(const [t,[f,d]] of timers)if(d===135){timers.delete(t);await f()}
const [route,{look:original}]=sent.pop();
if(route!=='preview'||original.some(Boolean)||api.getLook().join()!==before)throw Error('compare');
list.zoom.onclick();list.compare.onclick();await list.apply.onclick();
if(sent.at(-1)[1].look.join()!==before)throw Error('dress after comparison');
const limits=JSON.parse('['+load('Wardrobe.cs').match(/Limits=\{([^}]+)\}/)[1]+']');
if(api.limits.join()!=limits.join())throw Error('limits');
let total=0,items=0;
for(const [idx,[group,names]] of api.groups.entries()){
  click('category',idx);
  for(let [sub,name] of names.entries()){
    click('lines',sub);const [part,dye,model]=api.wardrobe[name];
    for(const [n,[id,title]] of model.entries()){
      click('items',n);
      if(api.getLook()[part]!==id)throw Error('select '+name+' '+title);
      if((part<=4||((part===6||part===10)&&id))&&list.items.children[n].children.length<2)throw Error("miniature missing "+name);
      items++;
      for(let i=0;i<Math.max(1,list.palette.children.length);i++){
        if(!list.dyes.hidden){click('palette',i);if(api.getLook()[dye]!==i)throw Error("palette");}
        await list.apply.onclick();const v=sent.at(-1)[1].look;if(v.length!==12||v.some((a,n)=>a>=limits[n]||a<0))throw Error("out of bounds");
        total++;
      }
    }
  }
}
click('category',1);click('items',2);click('category',2);click('lines',1);click('items',2);
if(api.getLook()[0]!==0||api.getLook()[2]!==4)throw Error('dress to skirt');
for(let i=0;i<7;i++){click('poses',i);for(let [t,[f,d]] of timers)if(d===135){timers.delete(t);await f()}}
const poses=sent.filter(([k])=>k==="preview").map(([,m])=>m.pose);
for(let i=0;i<16;i++){click('category',1);click('items',0);click('palette',i);list.save.onclick()}
if(api.getFavorites().length!==6)throw Error("max");
list.reset.onclick();if(api.getLook().some(Boolean))throw Error("reset");
const known=sent.filter(v=>v[0]==='message').map(r=>r[1].mood);
if(known.length!==27 || known.some(m=>!load("PhoneServer.cs").includes('"'+m+'"')))throw Error("reaction mismatch");
if(poses.join()!==",walk,sit,dance,chanel,wave,folha")throw Error("poses");
if(total<900)throw Error("colour controls");
return {combinations:combos.size,reactions:known.length,unknown:known.filter(m=>!load('PhoneServer.cs').includes('"'+m+'"')),panels:api.groups.length,sub:Object.keys(api.wardrobe).length,items,total,poses}
}
console.log(await test());
