using System;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
static class Shortcut {
 public static int Save(string desktop,string exe){
  object shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
  dynamic w=shell;
  try{
   for(int i=1;i<=50;i++){
    string name=i==1?"Feather Friends":"Feather Friends ("+i+")";
    string link=Path.Combine(desktop,name+".lnk");
    bool exists=File.Exists(link);
    dynamic item=w.CreateShortcut(link);
    try{
     if(exists){
      if(String.Equals((string)item.TargetPath,exe,StringComparison.OrdinalIgnoreCase)&&String.IsNullOrEmpty((string)item.Arguments)){
       Console.Write(name);return 0;
      }
      continue;
     }
     item.TargetPath=exe;item.WorkingDirectory=Path.GetDirectoryName(exe);
     item.Description="Feather Friends - updates inside Feather";item.IconLocation=exe+",0";item.Save();
     if(!File.Exists(link))return 1;
     Console.Write(name);return 0;
    }finally{Marshal.FinalReleaseComObject(item);}
   }
   return 1;
  }finally{Marshal.FinalReleaseComObject(shell);}
 }
}
