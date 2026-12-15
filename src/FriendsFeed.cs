using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.IO.Compression;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;
class Envelope {public string payload{get;set;} public string sig{get;set;}}
class Release {
 public string displayName{get;set;}
 public int version{get;set;} public string notes{get;set;} public int size{get;set;}
 public string sha{get;set;} public string[] parts{get;set;}
}
static class Feed {
 public const string Url="https://feather-access-f38d6a1.kingcrazyladyt.chatgpt.site/updates/";
 public const int Block=1048576;
 public static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
 public static string Digest(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","");}
 public static byte[] U(string text){return Encoding.UTF8.GetBytes(text);}
 public static Release Read(string body){
  var e=Json.Deserialize<Envelope>(body);
  if(body.Trim()=="{}")return null;
  using(var k=CngKey.Import(Convert.FromBase64String("RUNTMSAAAABq6IMt8hi9EFUERm1gMaDJ/T8vRv9DtamCvcJ8DProPXBQ4uVgrpcnPUFDwN66Z5EQwivJtB7E1c8GhSW6WpUO"),CngKeyBlobFormat.EccPublicBlob))
  using(var algo=new ECDsaCng(k)){
   algo.HashAlgorithm=CngAlgorithm.Sha256;
   if(!algo.VerifyData(U("classic1|"+e.payload),Convert.FromBase64String(e.sig)))throw new InvalidDataException("Release signature rejected.");
  }
  var r=Json.Deserialize<Release>(e.payload);
  if(r==null||r.parts==null||!System.Text.RegularExpressions.Regex.IsMatch(r.sha??"", @"\A[A-F0-9]{64}\z")||r.version<2||r.size<1||r.size>64*Block||r.parts.Length!=(r.size+Block-1)/Block||r.parts.Any(p=>!System.Text.RegularExpressions.Regex.IsMatch(p,"^[A-F0-9]{64}$")))throw new InvalidDataException();
  return r;
 }
 public static byte[] Request(string id){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  if(id!="latest"&&!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-F0-9]{64}\z"))throw new InvalidDataException();
  var req=(HttpWebRequest)WebRequest.Create(Url+id);
  req.AllowAutoRedirect=false;req.Timeout=id=="latest"?10000:30000;req.ReadWriteTimeout=req.Timeout;
  using(var res=(HttpWebResponse)req.GetResponse())using(var input=res.GetResponseStream())using(var result=new MemoryStream()){
   if(res.StatusCode!=HttpStatusCode.OK)throw new IOException("Unexpected feed response.");
   var buf=new byte[16384];int n;
   while((n=input.Read(buf,0,buf.Length))>0){result.Write(buf,0,n);if(result.Length>Block)throw new IOException();}
   return result.ToArray();
  }
 }
 public static string Latest(){return Encoding.UTF8.GetString(Request("latest"));}
 public static bool Allowed(string path){
  return new[]{"Start Feather.exe","Support/Menu.jar","Support/Source/FeatherMenu.java","Support/Source/Start.cs","Feather/resources/app.asar","READ ME FIRST.txt","Support/1.12.2.xml","Support/1.8.9.xml","Support/1.17.1.xml"}.Contains(path);
 }
 public static void Apply(Release r,byte[] bytes,string folder){
  if(bytes.Length!=r.size||Digest(bytes)!=r.sha)throw new InvalidDataException("Update checksum failed.");
  using(var z=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
   var seen=new HashSet<string>();long total=0;
   foreach(var entry in z.Entries){
    if(!Allowed(entry.FullName)||!seen.Add(entry.FullName)||(total+=entry.Length)>140L*Block)throw new InvalidDataException("Unexpected update file.");
    if(folder==null)continue;
    var path=Path.Combine(folder,entry.FullName);
    string tmp=path+"."+Guid.NewGuid().ToString("N");
    try{
     using(var src=entry.Open())using(var dst=File.Open(tmp,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
     File.Replace(tmp,path,null);
    }finally{if(File.Exists(tmp))File.Delete(tmp);}
   }
  }
 }
}

