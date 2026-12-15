using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;
[assembly: AssemblyTitle("Feather Friends Open")]
class Setup {
 static string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FeatherFriendsOpen");
 static string cache=Path.Combine(home,"release1.json"),pending=Path.Combine(home,"community-pending.json");
 static string Hash(Stream s){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
 static bool Valid(string path,string expected){
  if(!File.Exists(path))return false;
  using(var stream=File.OpenRead(path))return Hash(stream)==expected;
 }
 static Release Read(string file){return File.Exists(file)?Feed.Read(File.ReadAllText(file)):null;}
 static int Current(){var r=Read(cache);return r==null?1004:Math.Max(1004,r.version);}
 static void Accept(string version,string sha){
  string text=Feed.Latest();var next=Feed.Read(text);
  if(next==null||next.version<=Current()||next.version.ToString()!=version||next.sha!=sha)throw new InvalidDataException();
  using(var m=new MemoryStream()){
   foreach(string id in next.parts){var data=Feed.Request(id);m.Write(data,0,data.Length);}
   byte[] all=m.ToArray();Feed.Apply(next,all,null);
   File.WriteAllBytes(Path.Combine(home,next.sha+".zip"),all);
  }
  File.WriteAllText(pending+".tmp",text);
  if(File.Exists(pending))File.Replace(pending+".tmp",pending,null);else File.Move(pending+".tmp",pending);
 }
 static string Prepare(Release selected){
  var asm=Assembly.GetExecutingAssembly();
  string folder;
  var hashes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  using(var manifest=asm.GetManifestResourceStream("files")){
   folder=Path.Combine(home,Hash(manifest).Substring(0,16));manifest.Position=0;
   using(var reader=new StreamReader(manifest)){
    string line;while((line=reader.ReadLine())!=null)hashes.Add(line.Substring(65),line.Substring(0,64));
   }
  }
  if(!File.Exists(Runtime.Bundle))throw new FileNotFoundException("Feather Friends Open needs an existing Friends v26 installation or a matching client26.zip beside this app. See README.md for setup.");
  using(var zip=new ZipArchive(File.OpenRead(Runtime.Bundle),ZipArchiveMode.Read)){
   foreach(var entry in zip.Entries){
    string name=entry.FullName,expected;
    if(entry.Length>335544320||!hashes.TryGetValue(name,out expected)||name.Contains("..")||Path.IsPathRooted(name))throw new InvalidDataException("Invalid package.");
    hashes.Remove(name);string path=Path.Combine(folder,name);
    if(Valid(path,expected))continue;
    Directory.CreateDirectory(Path.GetDirectoryName(path));
    string temp=path+"."+Guid.NewGuid().ToString("N");
    try{
     using(var input=entry.Open())using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
     if(!Valid(temp,expected))throw new InvalidDataException("Invalid launcher files.");
     if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
    }finally{if(File.Exists(temp))File.Delete(temp);}
   }
   if(hashes.Count!=0)throw new InvalidDataException("Incomplete package.");
  }
  if(selected!=null)Feed.Apply(selected,File.ReadAllBytes(Path.Combine(home,selected.sha+".zip")),folder);
  Community.Attach(folder);return folder;
 }
 static bool Running(){return Process.GetProcessesByName("Feather Launcher").Length>0||Process.GetProcessesByName("Start Feather").Length>0;}
 [STAThread] static int Main(string[] args){
  bool test=args.Length==1&&args[0]=="--verify",accept=args.Length==3&&args[0]=="--accept";
  try{
   
   if(args.Length==1 && args[0]=="--desktop-shortcut")return Shortcut.Save(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Application.ExecutablePath);
   if(args.Length==1 && args[0]=="--check-updates"){
    var remote=File.Exists(Runtime.Bundle)?Feed.Read(Feed.Latest()):null;
    string json=Feed.Json.Serialize(remote!=null && remote.version>Current()?remote:null);
    using(var output=Console.OpenStandardOutput()){var data=Feed.U(json);output.Write(data,0,data.Length);}
    return 0;
   }
   if(test)return Runtime.Ready(Runtime.Installed)?0:3;
   if(args.Length==1&&args[0]=="--verify-package"){
    home=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
    try{ return Runtime.Ready(Prepare(null))?0:3; }
    finally{if(Directory.Exists(home))Directory.Delete(home,true);}
   }
   Directory.CreateDirectory(home);
   if(accept){if(!File.Exists(Runtime.Bundle))return 3;Accept(args[1],args[2]);return 0;}
   if(args.Length==1&&args[0]=="--restart"){
    for(int i=0;i<180&&Running();i++)Thread.Sleep(150);
   }
   if(!test&&Running())return 2;
   bool owns;using(var mutex=new Mutex(true,@"Local\FeatherClassicUpdatesStarting",out owns)){
    if(!owns)return 2;
    Release current=Read(cache),staged=test?null:Read(pending),next=null;bool error=false;string folder;
    if(current!=null&&current.version<=1004)current=null;
    if(current==null && staged==null && Runtime.Ready(Runtime.Installed))folder=Runtime.Installed;
    else if(staged!=null&&staged.version>Current()){
     try{
      folder=Prepare(staged);
      if(File.Exists(cache))File.Replace(pending,cache,null);else File.Move(pending,cache);
     }catch{folder=Prepare(current);error=true;}
    }else folder=Prepare(current);
    if(test)return 0;
    int installed=Current();
    
    var state=Feed.Json.Serialize(new{version=installed,error,next});
    var start=new ProcessStartInfo(Path.Combine(folder,"Start Feather.exe")){WorkingDirectory=folder,UseShellExecute=false};
    start.EnvironmentVariables["FEATHER_COMMUNITY_STATE"]=Convert.ToBase64String(Encoding.UTF8.GetBytes(state));
    start.EnvironmentVariables["FEATHER_COMMUNITY_EXE"]=Application.ExecutablePath;
    Process.Start(start);
   }
   return 0;
  }catch(Exception e){
   if(!test&&!accept&&args.Length==0)MessageBox.Show(e.Message,"Feather Friends Open");
   else Console.Error.WriteLine(e.Message);
   return 1;
  }
 }
}


