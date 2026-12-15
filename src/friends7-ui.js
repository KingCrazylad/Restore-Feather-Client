;(()=>{
 if(!window.communityRelease||window.top!==window)return;
 let state=window.communityRelease.status();
 const mount=()=>{
  if(!document.body||!document.querySelector('feather-launcher-header'))return;
  watch.disconnect();
  const host=document.createElement('div');host.id='community-release-panel';
  host.style.cssText='position:fixed;right:2.5%;top:9rem;width:min(435px,94vw);z-index:2147483000;-webkit-app-region:no-drag;pointer-events:auto';
  const root=host.attachShadow({mode:'closed'});
  root.innerHTML='<style>*{box-sizing:border-box}article{background:#111417;color:#fff;border:1px solid #34383d;border-radius:17px;box-shadow:0 15px 50px #0009;overflow:hidden;font:15px/1.48 "Segoe UI",sans-serif;animation:show .2s ease-out;padding:21px 22px;max-height:72vh;overflow:auto}header{display:flex;align-items:center;gap:10px;font-size:12px;letter-spacing:1.2px;font-weight:700;color:#d5d8dc}svg{width:21px;height:21px;color:#ff5158}small{margin-left:auto;color:#a8b1bb;font-size:12px;letter-spacing:.2px}h2{font-size:23px;line-height:1.2;overflow-wrap:anywhere;margin:15px 0 7px}p{color:#c4c9d1;white-space:pre-wrap;overflow-wrap:anywhere;margin:0 0 14px}footer{display:flex;gap:10px;flex-wrap:wrap}button{border:none;border-radius:99px;padding:12px 10px;flex:1 1 154px;background:#30353d;color:white;font:600 14px "Segoe UI",sans-serif;cursor:pointer}button:hover{filter:brightness(1.16)}button:focus-visible{outline:2px solid white}button:last-child{background:#d8313b}button:disabled{opacity:.55;cursor:wait}aside{height:3px;background:#343840;border-radius:3px;overflow:hidden;margin-top:16px}aside:after{content:"";display:block;width:35%;height:100%;background:#fb4853;animation:pulse 1s ease-in-out infinite alternate}@keyframes pulse{to{transform:translateX(185%)}}@keyframes show{from{opacity:0;transform:translateY(-7px)}}[hidden]{display:none!important}</style><article aria-live="polite"><header><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M4 12a8 8 0 1 1 16 0M12 6v10m-4-4 4 4 4-4M5 20h14"/></svg>FEATHER UPDATES<small></small></header><h2>Checking for updates…</h2><p hidden></p><aside></aside><footer hidden><button>Keep current version</button><button>Update and restart</button></footer></article>';
  const el=x=>root.querySelector(x),title=el('h2'),notes=el('p'),buttons=el('footer'),track=el('aside'),badge=el('small');
  badge.textContent='Community · Build '+state.version;
  document.body.append(host);
  const header=document.querySelector('feather-launcher-header feather-launcher-shared-header');
  const area=document.createElement('div');
  area.style.cssText='display:flex;justify-content:center;align-items:center;min-width:0;-webkit-app-region:no-drag';
  const button=document.createElement('button');
  button.type='button';button.textContent='Create desktop shortcut';
  button.title='Create a Feather Friends shortcut to this EXE. Keep this file in its current folder.';
  button.style.cssText='cursor:pointer;border:1px solid #373c41;border-radius:18px;padding:8px 13px;color:white;background:#1b1f24;font:600 13px "Segoe UI",sans-serif;-webkit-app-region:no-drag';
  button.onclick=async()=>{
   button.disabled=true;
   const name=await window.communityRelease.shortcut();
   button.textContent=name?name+' shortcut ready':'Retry creating shortcut';
   button.disabled=!!name;
   if(name){button.style.color='#93e6ba';button.title='Open '+name+' from your desktop. Keep this EXE in its current folder.'}
  };
  area.append(button);
  const right=header?.querySelector('.right'),logo=header?.querySelector('button.logo');
  if(right&&logo&&right.parentNode===header&&right.getBoundingClientRect().left-logo.getBoundingClientRect().right>215){
   logo.style.marginRight='0';header.insertBefore(area,right);
  }else{
   area.style.cssText+=';position:fixed;right:22px;bottom:12px;z-index:2000000';document.body.append(area);
  }
  Promise.all([window.communityRelease.check(),new Promise(done=>setTimeout(done,900))]).then(([result])=>{
   state={...state,...result};
   track.hidden=true;
   if(!state.next){
    title.textContent=state.error?'Couldn’t check for updates':'Feather is up to date';
    setTimeout(()=>host.remove(),state.error?4000:1700);return;
   }
   const n=state.next;
   title.textContent=n.displayName||'New version available';
   badge.textContent='Build '+state.version+' → '+n.version;
   notes.textContent=(n.notes||'').replace((n.displayName||'')+'\n\n','')||'A signed community update is available.';
   notes.hidden=buttons.hidden=false;
   const [keep,update]=buttons.children;
   keep.onclick=()=>host.remove();
   update.onclick=async()=>{
    keep.disabled=update.disabled=true;track.hidden=false;title.textContent='Downloading update…';
    if(await window.communityRelease.install()){title.textContent='Restarting Feather…';return}
    title.textContent='Update couldn’t be installed';notes.textContent='Your current version is still available. Reopen Feather to check for a newer release.';
    track.hidden=true;keep.disabled=update.disabled=false;
   }
  });
 };
 const watch=new MutationObserver(mount);watch.observe(document.documentElement,{subtree:true,childList:true});mount();
})();

