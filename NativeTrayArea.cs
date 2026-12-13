using System;
using System.IO;
using System.Runtime.InteropServices;

namespace FluentDock {
 public static class NativeTrayArea {
  static IntPtr lastWindow;
  static string lastShape;
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32.dll")]static extern int GetWindowRgn(IntPtr hwnd,IntPtr region);
  [DllImport("user32.dll")]static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool redraw);
  [DllImport("gdi32.dll")]static extern IntPtr CreateRectRgn(int left,int top,int right,int bottom);
  [DllImport("gdi32.dll")]static extern IntPtr CreateRoundRectRgn(int left,int top,int right,int bottom,int ellipseWidth,int ellipseHeight);
  [DllImport("gdi32.dll")]static extern uint GetRegionData(IntPtr region,uint count,IntPtr data);
  [DllImport("gdi32.dll")]static extern int GetRgnBox(IntPtr region,out ShellBridge.Rect rect);
  [DllImport("gdi32.dll")]static extern IntPtr ExtCreateRegion(IntPtr transform,uint count,IntPtr data);
  [DllImport("gdi32.dll")]static extern int CombineRgn(IntPtr destination,IntPtr first,IntPtr second,int mode);
  [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
  public static int Width(IntPtr hwnd){var tray=FindWindowEx(hwnd,IntPtr.Zero,"TrayNotifyWnd",null);ShellBridge.Rect box;return tray!=IntPtr.Zero&&ShellBridge.GetWindowRect(tray,out box)?Math.Max(0,box.Right-box.Left):0;}
  public static ShellBridge.Rect? Bounds(IntPtr hwnd){var tray=FindWindowEx(hwnd,IntPtr.Zero,"TrayNotifyWnd",null);ShellBridge.Rect box;return tray!=IntPtr.Zero&&ShellBridge.GetWindowRect(tray,out box)?(ShellBridge.Rect?)box:null;}
  public static bool HasRegion(IntPtr hwnd){IntPtr region=CreateRectRgn(0,0,0,0);try{return GetWindowRgn(hwnd,region)!=0;}finally{DeleteObject(region);}}
  public static ShellBridge.Rect? RegionBounds(IntPtr hwnd){IntPtr region=CreateRectRgn(0,0,0,0);try{if(GetWindowRgn(hwnd,region)==0)return null;ShellBridge.Rect rect;return GetRgnBox(region,out rect)!=0?(ShellBridge.Rect?)rect:null;}finally{DeleteObject(region);}}
  public static void Capture(IntPtr hwnd,string path){IntPtr region=CreateRectRgn(0,0,0,0);try{if(GetWindowRgn(hwnd,region)==0){File.WriteAllBytes(path,new byte[0]);return;}uint size=GetRegionData(region,0,IntPtr.Zero);if(size==0||size>1024*1024)throw new InvalidOperationException("Não foi possível preservar a área original do Windows.");IntPtr data=Marshal.AllocHGlobal((int)size);try{if(GetRegionData(region,size,data)==0)throw new InvalidOperationException("Falha ao preservar a área original.");var bytes=new byte[size];Marshal.Copy(data,bytes,0,(int)size);File.WriteAllBytes(path,bytes);}finally{Marshal.FreeHGlobal(data);}}finally{DeleteObject(region);}}
  public static void Restore(IntPtr hwnd,string path){if(hwnd==IntPtr.Zero||!ShellBridge.IsWindow(hwnd)||!File.Exists(path))return;byte[] bytes=File.ReadAllBytes(path);if(bytes.Length==0){SetWindowRgn(hwnd,IntPtr.Zero,true);return;}IntPtr data=Marshal.AllocHGlobal(bytes.Length),region=IntPtr.Zero;try{Marshal.Copy(bytes,0,data,bytes.Length);region=ExtCreateRegion(IntPtr.Zero,(uint)bytes.Length,data);if(region!=IntPtr.Zero&&SetWindowRgn(hwnd,region,true)!=0)region=IntPtr.Zero;}finally{if(region!=IntPtr.Zero)DeleteObject(region);Marshal.FreeHGlobal(data);}}
  public static bool Show(IntPtr hwnd){var tray=FindWindowEx(hwnd,IntPtr.Zero,"TrayNotifyWnd",null);ShellBridge.Rect whole,box;if(tray==IntPtr.Zero||!ShellBridge.GetWindowRect(hwnd,out whole)||!ShellBridge.GetWindowRect(tray,out box)||box.Right-box.Left<80)return false;string shape=whole.Left+":"+whole.Top+":"+whole.Right+":"+whole.Bottom+":"+box.Left+":"+box.Right;var current=RegionBounds(hwnd);if(lastWindow==hwnd&&lastShape==shape&&current.HasValue&&Math.Abs(current.Value.Left-(box.Left-whole.Left))<=1&&Math.Abs(current.Value.Right-(whole.Right-whole.Left))<=1){if(!ShellBridge.IsWindowVisible(hwnd))ShellBridge.ShowWindow(hwnd,4);return true;}IntPtr region=CreateRoundRectRgn(Math.Max(0,box.Left-whole.Left),0,whole.Right-whole.Left,whole.Bottom-whole.Top,32,32);if(region==IntPtr.Zero)return false;IntPtr seam=CreateRectRgn(Math.Max(0,box.Left-whole.Left),0,Math.Min(whole.Right-whole.Left,box.Left-whole.Left+18),whole.Bottom-whole.Top);if(seam!=IntPtr.Zero){CombineRgn(region,region,seam,2);DeleteObject(seam);}if(SetWindowRgn(hwnd,region,true)==0){DeleteObject(region);return false;}lastWindow=hwnd;lastShape=shape;if(!ShellBridge.IsWindowVisible(hwnd))ShellBridge.ShowWindow(hwnd,4);return true;}
  public static void EmergencyRestore(){try{string home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FluentDock");var files=new DirectoryInfo(home).GetFiles("restore-*.ready.region");Array.Sort(files,(a,b)=>b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));var bars=ShellBridge.Taskbars();if(files.Length>0&&bars.Count>0)Restore(bars[0],files[0].FullName);}catch{}}
 }
}
