using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BifrostBar {
 public static class ShellIcons {
  [StructLayout(LayoutKind.Sequential)]struct Key{public Guid Format;public uint Id;}
  [StructLayout(LayoutKind.Explicit,Size=24)]struct Value{[FieldOffset(0)]public ushort Type;[FieldOffset(8)]public IntPtr Pointer;}
  [StructLayout(LayoutKind.Sequential)]struct Size{public int Width,Height;}
  [ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Store{
   [PreserveSig]int GetCount(out uint count);[PreserveSig]int GetAt(uint index,out Key key);[PreserveSig]int GetValue(ref Key key,out Value value);[PreserveSig]int SetValue(ref Key key,ref Value value);[PreserveSig]int Commit();
  }
  [ComImport,Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ImageFactory{[PreserveSig]int GetImage(Size size,uint flags,out IntPtr bitmap);}
  [DllImport("shell32.dll")]static extern int SHGetPropertyStoreForWindow(IntPtr hwnd,ref Guid id,out Store store);
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHCreateItemFromParsingName(string name,IntPtr context,ref Guid id,out ImageFactory factory);
  [DllImport("ole32.dll")]static extern int PropVariantClear(ref Value value);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
  [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern int GetApplicationUserModelId(IntPtr process,ref uint length,StringBuilder text);
  static string AppId(IntPtr hwnd){
   Store store=null;
   try{Guid iid=typeof(Store).GUID;if(SHGetPropertyStoreForWindow(hwnd,ref iid,out store)==0){var key=new Key{Format=new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"),Id=5};Value value;if(store.GetValue(ref key,out value)==0){try{if(value.Type==31&&value.Pointer!=IntPtr.Zero)return Marshal.PtrToStringUni(value.Pointer);}finally{PropVariantClear(ref value);}}}}catch{}finally{if(store!=null)Marshal.FinalReleaseComObject(store);}
   uint pid;GetWindowThreadProcessId(hwnd,out pid);IntPtr process=OpenProcess(0x1000,false,pid);if(process==IntPtr.Zero)return null;
   try{uint length=0;if(GetApplicationUserModelId(process,ref length,null)!=122||length==0||length>16384)return null;var text=new StringBuilder((int)length);return GetApplicationUserModelId(process,ref length,text)==0?text.ToString():null;}catch{return null;}finally{CloseHandle(process);}
  }
  static readonly System.Collections.Generic.Dictionary<string,ImageSource> runtimeIcons=new System.Collections.Generic.Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
  public static ImageSource RuntimePackageIcon(string executable){
   if(string.IsNullOrEmpty(executable))return null;ImageSource image;if(runtimeIcons.TryGetValue(executable,out image))return image;
   image=null;
   try{
    string prefix=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Packages")+Path.DirectorySeparatorChar;
    if(executable.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){
     string family=executable.Substring(prefix.Length).Split(Path.DirectorySeparatorChar)[0];
     using(var repository=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")){
      if(repository!=null)foreach(string package in repository.GetSubKeyNames()){
       var parts=package.Split('_');if(parts.Length<5||parts[0]+"_"+parts[parts.Length-1]!=family)continue;
       using(var registration=repository.OpenSubKey(package)){
        string root=registration.GetValue("PackageRootFolder","") as string;if(string.IsNullOrEmpty(root))continue;
        string manifest=Path.Combine(root,"AppxManifest.xml");if(!File.Exists(manifest))continue;
        var xml=new System.Xml.XmlDocument{XmlResolver=null};xml.Load(manifest);
        foreach(System.Xml.XmlNode app in xml.SelectNodes("//*[local-name()='Application']")){
         var attr=app.Attributes["Executable"];if(attr==null||!string.Equals(Path.GetFileName(attr.Value),Path.GetFileName(executable),StringComparison.OrdinalIgnoreCase))continue;
         string installed=Path.GetFullPath(Path.Combine(root,attr.Value));if(!installed.StartsWith(root+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))continue;
         image=PackageIcon(installed);if(image!=null)break;
        }
       }
       if(image!=null)break;
      }
     }
    }
   }catch{}
   runtimeIcons[executable]=image;return image;
  }
  public static ImageSource PackageIcon(string executable){
   try{
    var directory=Directory.GetParent(executable);
    for(int depth=0;directory!=null&&depth<6;depth++,directory=directory.Parent){
     string manifest=Path.Combine(directory.FullName,"AppxManifest.xml");if(!File.Exists(manifest))continue;
     var xml=new System.Xml.XmlDocument{XmlResolver=null};xml.Load(manifest);
     foreach(System.Xml.XmlNode app in xml.SelectNodes("//*[local-name()='Application']")){
      var attr=app.Attributes["Executable"];if(attr==null)continue;string relative=attr.Value.Replace('/',Path.DirectorySeparatorChar);if(!string.Equals(Path.GetFullPath(Path.Combine(directory.FullName,relative)),executable,StringComparison.OrdinalIgnoreCase))continue;
      var visual=app.SelectSingleNode("./*[local-name()='VisualElements']");if(visual==null)continue;var logo=visual.Attributes["Square44x44Logo"]??visual.Attributes["Logo"];if(logo==null)continue;
      string path=Path.GetFullPath(Path.Combine(directory.FullName,logo.Value.Replace('/',Path.DirectorySeparatorChar)));if(!path.StartsWith(directory.FullName+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))continue;
      {string folder=Path.GetDirectoryName(path);if(!Directory.Exists(folder))continue;string stem=Path.GetFileNameWithoutExtension(path);path=Directory.GetFiles(folder,stem+"*.png").OrderByDescending(p=>(p.Contains("targetsize-256")?600:p.Contains("targetsize-128")?550:p.Contains("targetsize-96")?500:p.Contains("targetsize-64")?450:p.Contains("scale-400")?400:p.Contains("scale-200")?300:100)+(p.Contains("altform-unplated")?10:0)).FirstOrDefault();}
      if(path==null||!File.Exists(path))continue;using(var file=File.OpenRead(path)){var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=file;image.EndInit();image.Freeze();return image;}
     }
    }
   }catch{}return null;
  }
  public static ImageSource ForWindow(IntPtr hwnd){
   ImageFactory factory=null;IntPtr bitmap=IntPtr.Zero;
   try{string app=AppId(hwnd);if(string.IsNullOrWhiteSpace(app))return null;Guid iid=typeof(ImageFactory).GUID;if(SHCreateItemFromParsingName(@"::{4234D49B-0245-4DF3-B780-3893943456E1}\"+app,IntPtr.Zero,ref iid,out factory)!=0)return null;if(factory.GetImage(new Size{Width=128,Height=128},5,out bitmap)!=0||bitmap==IntPtr.Zero)return null;var image=Imaging.CreateBitmapSourceFromHBitmap(bitmap,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();return image;}catch{return null;}finally{if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);if(factory!=null)Marshal.FinalReleaseComObject(factory);}
  }
 }
}
