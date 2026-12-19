'use strict';
const $=id=>document.getElementById(id);
const paths={
 phone:'M7 2h10q2 0 2 2v16q0 2-2 2H7q-2 0-2-2V4q0-2 2-2ZM11 18.5h2',
 help:'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0ZM9.3 9a2.8 2.8 0 1 1 4.1 2.5q-1.4.7-1.4 2.1M12 17h.01',
 link:'M10 13a5 5 0 0 0 7.5.5l3-3a5 5 0 0 0-7-7l-1.8 1.8M14 11a5 5 0 0 0-7.5-.5l-3 3a5 5 0 0 0 7 7l1.8-1.8',
 paste:'M8 5H6q-2 0-2 2v13q0 2 2 2h12q2 0 2-2V7q0-2-2-2h-2M9 2h6q1 0 1 1v3q0 1-1 1H9q-1 0-1-1V3q0-1 1-1Z',
 x:'M6 6l12 12M6 18 18 6',
 video:'M4 5h10q2 0 2 2v10q0 2-2 2H4q-2 0-2-2V7q0-2 2-2ZM16 10l6-4v12l-6-4',
 music:'M9 17V5l12-3v12M9 17q0 3-3.5 3T2 17t3.5-3T9 17ZM21 14q0 3-3.5 3T14 14t3.5-3T21 14Z',
 screen:'M4 4h16q2 0 2 2v10q0 2-2 2H4q-2 0-2-2V6q0-2 2-2ZM8 21h8M12 18v3',
 wave:'M2 10v4M6 7v10M10 3v18M14 6v12M18 9v6M22 11v2',
 download:'M12 3v12M6 9l6 6 6-6M3 15v4q0 2 2 2h14q2 0 2-2v-4',
 check:'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0ZM7.5 12l3 3 6-6',
 history:'M3 4v5h5M3 9a9.5 9.5 0 1 1 .6 7M12 7v5l3 2'
};
function icon(k){return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.85" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="'+paths[k]+'"/></svg>'}
document.querySelectorAll('[data-i]').forEach(i=>i.innerHTML=icon(i.dataset.i));
let client=[...crypto.getRandomValues(new Uint8Array(16))].map(x=>x.toString(16).padStart(2,'0')).join('');
try{client=localStorage.getItem('clipdock-browser')||client;localStorage.setItem('clipdock-browser',client)}catch{}
const root=new URL('./',location.href);
let video=true,state=null,timer,seq=0;
function message(id,text=''){$(id).hidden=!text;$(id).textContent=text}
async function request(path,data={}){
 const response=await fetch(new URL(path,root),{method:'POST',headers:{'X-Clipdock':client,'Content-Type':'application/json'},body:JSON.stringify(data),cache:'no-store'});
 if(response.status===404)throw new Error('Reopen Clipdock on the PC and scan a fresh QR code.');
 const result=await response.json();if(result.error)throw new Error(result.error);return result
}
function change(){
 $('video').setAttribute('aria-pressed',String(video));$('audio').setAttribute('aria-pressed',String(!video));
 $('vidbox').hidden=!video;$('audbox').hidden=video;
 $('submit').querySelector('span').textContent='Download '+(video?'MP4':$('format').value.toUpperCase());
}
$('video').onclick=()=>{video=true;change()};
$('audio').onclick=()=>{video=false;change()};$('format').onchange=change;
function edit(){message('error');$('clear').hidden=!$('link').value;$('paste').hidden=!$('clear').hidden||!navigator.clipboard?.readText}
$('link').oninput=edit;
$('clear').onclick=()=>{$('link').value='';edit();$('link').focus()};
$('paste').onclick=async()=>{
 try{const t=await navigator.clipboard.readText();if(!t)throw Error();$('link').value=t.trim();edit()}
 catch{$('link').focus();message('error','Paste directly into the link field.')}
};
edit();change();
if(matchMedia('(max-width:680px)').matches)$('link').placeholder='Paste video link';
$('download').onsubmit=async e=>{
 e.preventDefault();message('error');
 let url=$('link').value.trim();
 if(!url){$('link').focus();message('error','Add a video link to start.');return}
 $('submit').disabled=true;
 try{
  await request('start',{url,format:video?'mp4':$('format').value,res:$('quality').value,rate:$('rate').value});
  $('link').value='';edit();await refresh();
  $('items').scrollIntoView({block:'nearest',behavior:'smooth'});
 }catch(e){message('error',e.message)}finally{$('submit').disabled=false}
};
function el(tag,cls,text){const node=document.createElement(tag);node.className=cls;if(text)node.textContent=text;return node}
function card(item){
 const row=el('div','item'),data=el('div','data'),badge=el('i','badge'+(item.format==='mp4'?'':' sound'));
 badge.innerHTML=icon(item.format==='mp4'?'video':'music');
 const title=el('div','title',item.title);title.title=item.title;data.append(title);
 const info=item.format.toUpperCase()+' · '+item.details;
 if(item.error)data.append(el('div',item.error==='Canceled'?'sub':'notice',item.error));
 else if(item.ready)data.append(el('div','sub',info+' · '+(item.size/1e6).toFixed(1)+' MB'));
 else{
  data.append(el('div','sub',item.stage+(item.progress>=0?' · '+item.progress+'%':'')));
  const bar=el('div','bar'),fill=el('b',item.progress<0?'busy':'');
  if(item.progress>=0)fill.style.width=item.progress+'%';
  bar.append(fill);data.append(bar)
 }
 row.append(badge,data);
 if(item.ready){
  const save=el('a','save','Save file');save.download=item.name;save.href=new URL('file/'+item.id,root);row.append(save)
 }
 const remove=el('button','plain');
 remove.innerHTML=icon('x');remove.title=item.finished?'Remove from recent downloads':'Cancel download';
 remove.setAttribute('aria-label',remove.title);remove.onclick=async()=>{try{await request('remove',{id:item.id});await refresh()}catch(e){message('offline',e.message)}};
 row.append(remove);return row
}
let drawn='';
function draw(){
 const {items,pc,links}=state;
 $('phone').hidden=!pc;
 $('phone').querySelector('span').textContent=links.length?'iPhone sharing':'Connect iPhone';
 $('phone').setAttribute('aria-label',$('phone').querySelector('span').textContent);
 $('desktophelp').hidden=!pc;
 if(JSON.stringify(items)===drawn)return;
 drawn=JSON.stringify(items);
 $('empty').hidden=!!items.length;
 $('clean').hidden=!items.some(i=>i.finished);
 $('items').replaceChildren(...items.map(card))
}
async function refresh(){
 const ticket=++seq;clearTimeout(timer);
 try{const data=await request('state');if(ticket!==seq)return;state=data;message('offline');draw()}
 catch{message('offline','Connection lost. Keep Clipdock open on the PC and check your Wi-Fi.')}
 if(ticket===seq)timer=setTimeout(refresh,state?.items.some(i=>!i.finished)?850:6000)
}
$('clean').onclick=async()=>{
 try{for(const i of state.items.filter(i=>i.finished))await request('remove',{id:i.id});await refresh()}
 catch(e){message('offline',e.message)}
};
function openDialog(pair){
 $('pairing').hidden=!pair;$('about').hidden=pair;
 if(pair){message('pair-error');setupQR(state.links)}
 $('dialog').showModal()
}
$('help').onclick=()=>openDialog(false);$('phone').onclick=()=>openDialog(true);
$('close').onclick=()=>$('dialog').close();
$('dialog').onclick=e=>{if(e.target===$('dialog'))$('dialog').close()};
function setupQR(links){
 $('qrview').hidden=!links.length;$('intro').hidden=!!links.length;$('networks').hidden=links.length<2;
 $('network').replaceChildren(...links.map(link=>new Option(new URL(link).host,link)));
 if(links.length)code()
}
function code(){
 $('copy').textContent='Copy link';
 const qr=qrcode(0,'M');qr.addData($('network').value);qr.make();
 $('qrcode').innerHTML=qr.createSvgTag(5,14)
}
$('network').onchange=code;
$('enable').onclick=async()=>{
 $('enable').disabled=true;message('pair-error');
 try{setupQR((await request('share')).links);await refresh()}catch(e){message('pair-error',e.message)}finally{$('enable').disabled=false}
};
$('disable').onclick=async()=>{try{await request('disconnect');setupQR([]);await refresh()}catch(e){message('pair-error',e.message)}};
$('copy').onclick=async()=>{try{await navigator.clipboard.writeText($('network').value);$('copy').textContent='Copied'}catch{message('pair-error',$('network').value)}};
document.addEventListener('visibilitychange',()=>{if(!document.hidden)refresh()});refresh();
