using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text;
using System.Reflection;
using Map=System.Collections.Generic.Dictionary<string,object>;
static class Community {
 static Map Files(Map item){return (Map)item["files"];}
 static string Script(string name){
  using(var r=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)))return r.ReadToEnd();
 }
 public static void Attach(string folder){
  string path=Path.Combine(folder,@"Feather\resources\app.asar");
  var json=new JavaScriptSerializer{MaxJsonLength=16777216};
  var data=File.ReadAllBytes(path);
  int start=8+BitConverter.ToInt32(data,4);
  var root=Files((Map)json.DeserializeObject(Encoding.UTF8.GetString(data,16,BitConverter.ToInt32(data,12))));
  var launcher=Files((Map)Files((Map)root["dist"])["launcher"]);
  var preload=Files((Map)Files((Map)root["electron-launcher"])["preload"]);
  var parts=new List<byte[]>();
  foreach(string id in new[]{"ui","preload"}){
   var f=(Map)(id=="ui"?launcher.Single(k=>k.Key.StartsWith("main.")&&k.Key.EndsWith(".js")).Value:preload["preload.js"]);
   var text=Encoding.UTF8.GetString(data,start+Convert.ToInt32(f["offset"]),Convert.ToInt32(f["size"]));
   var integrity=(Map)f["integrity"];
   if(text.Contains("openPlayerBans")||text.Contains("classic-player-bans")||Feed.Digest(Feed.U(text)).ToLowerInvariant()!=(string)integrity["hash"])throw new InvalidDataException("Unexpected community files.");
   var output=Feed.U(id=="ui"?Script(id)+"\n"+text:text+"\n"+Script(id));
   f["offset"]=(data.Length-start+parts.Sum(b=>b.Length)).ToString();f["size"]=output.Length;
   integrity["hash"]=Feed.Digest(output).ToLowerInvariant();
   var blocks=new List<string>();int step=Convert.ToInt32(integrity["blockSize"]);
   for(int i=0;i<output.Length;i+=step){
    var part=new byte[Math.Min(step,output.Length-i)];Buffer.BlockCopy(output,i,part,0,part.Length);
    blocks.Add(Feed.Digest(part).ToLowerInvariant());
   }
   integrity["blocks"]=blocks;parts.Add(output);
  }
  byte[] header=Feed.U(json.Serialize(new{files=root}));int padded=(header.Length+3)&~3;
  string temp=path+".new";
  using(var writer=new BinaryWriter(File.Create(temp))){
   writer.Write(4);writer.Write(padded+8);writer.Write(padded+4);writer.Write(header.Length);
   writer.Write(header);writer.Write(new byte[padded-header.Length]);writer.Write(data,start,data.Length-start);
   foreach(var p in parts)writer.Write(p);
  }
  File.Replace(temp,path,null);
 }
}
