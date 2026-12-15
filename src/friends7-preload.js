;(()=>{
 if(location.protocol!=='file:'||!process.env.FEATHER_COMMUNITY_EXE||!process.env.FEATHER_COMMUNITY_STATE)return;
 const state=JSON.parse(Buffer.from(process.env.FEATHER_COMMUNITY_STATE,'base64').toString('utf8'));
 const owner=process.env.FEATHER_COMMUNITY_EXE,child=require('child_process');
 let applying=false;
 contextBridge.exposeInMainWorld('communityRelease',{
  status:()=>({version:state.version}),
  shortcut:()=>new Promise(resolve=>{
   if(location.protocol!=='file:')return resolve('');
   child.execFile(owner,['--desktop-shortcut'],{windowsHide:true,timeout:30000,encoding:'utf8'},(err,out)=>resolve(err?'':out.trim()));
  }),
  check:()=>new Promise(resolve=>{
   child.execFile(owner,['--check-updates'],{windowsHide:true,timeout:14000,encoding:'utf8'},(err,out)=>{
    try{if(err)throw err;state.next=JSON.parse(out);resolve({next:state.next,error:state.error})}
    catch{resolve({error:true,next:null})}
   });
  }),
  install:async()=>{
   if(applying||!state.next||location.protocol!=='file:')return false;
   applying=true;
   try{
    await new Promise((resolve,reject)=>child.execFile(owner,['--accept',String(state.next.version),state.next.sha],{windowsHide:true,timeout:300000},err=>err?reject(err):resolve()));
    const restart=child.spawn(owner,['--restart'],{windowsHide:true,stdio:'ignore',detached:true});
    await new Promise((resolve,reject)=>{restart.once('spawn',resolve);restart.once('error',reject)});
    restart.unref();setTimeout(()=>app.quit(),250);return true;
   }catch{applying=false;return false}
  }
 });
})();

