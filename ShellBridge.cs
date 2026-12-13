using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FluentDock {
 public class OpenWindow {
  public IntPtr Handle,IconHandle; public string Title, Path, Key, ClassName;
 }
 public static class ShellBridge {
  [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left,Top,Right,Bottom; public Rect(int l,int t,int r,int b){Left=l;Top=t;Right=r;Bottom=b;} }
  [StructLayout(LayoutKind.Sequential)] public struct AppBarData { public int Size; public IntPtr Window; public uint Callback,Edge; public Rect Bounds; public IntPtr Param; }
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Auto)] struct MonitorInfo {public int Size;public Rect Monitor,Work;public uint Flags;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct ShellFileInfo{public IntPtr Icon;public int Index;public uint Attributes;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string Type;}
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attributes,out ShellFileInfo info,uint size,uint flags);
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHDefExtractIcon(string path,int index,uint flags,out IntPtr large,out IntPtr small,uint size);
  [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
  public delegate bool EnumWindow(IntPtr handle,IntPtr arg);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindow callback,IntPtr arg);
  [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr parent,EnumWindow callback,IntPtr arg);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr handle);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr handle);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr handle,out Rect rect);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr handle,StringBuilder text,int count);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr handle,StringBuilder text,int count);
  [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr handle,uint command);
  [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr handle);
  [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr handle);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
  [DllImport("user32.dll")]static extern IntPtr GetShellWindow();
  [DllImport("oleacc.dll")]static extern int AccessibleObjectFromWindow(IntPtr hwnd,uint objectId,ref Guid id,[MarshalAs(UnmanagedType.Interface)]out object accessible);
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")] static extern IntPtr GetWindowLong(IntPtr handle,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW",SetLastError=true)]static extern IntPtr SetWindowLong(IntPtr handle,int index,IntPtr value);
  [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr handle,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle,out uint pid);
  [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder text,ref uint count);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
  [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr handle);
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr handle,int command);
  [DllImport("user32.dll",SetLastError=true)]static extern bool PostMessage(IntPtr handle,uint message,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr handle);
  [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr handle,uint flags);
  [DllImport("user32.dll",CharSet=CharSet.Auto)] static extern bool GetMonitorInfo(IntPtr monitor,ref MonitorInfo info);
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr handle,int attr,out int value,int size);
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr handle,int attr,ref int value,int size);
  [DllImport("shell32.dll")] public static extern UIntPtr SHAppBarMessage(uint message,ref AppBarData data);
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint msg,IntPtr wp,IntPtr lp,uint flags,uint timeout,out IntPtr result);
  [DllImport("user32.dll",EntryPoint="GetClassLongPtrW")] static extern IntPtr GetClassLong(IntPtr hwnd,int index);
  public static string WindowClass(IntPtr hwnd){var text=new StringBuilder(256);GetClassName(hwnd,text,text.Capacity);return text.ToString();}
  public static string ForegroundProcess(){try{uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);using(var process=Process.GetProcessById((int)pid))return process.ProcessName;}catch{return "";}}
  public static string ProcessPath(uint pid){var process=OpenProcess(0x1000,false,pid);if(process==IntPtr.Zero)return "";try{uint size=32768;var text=new StringBuilder((int)size);return QueryFullProcessImageName(process,0,text,ref size)?text.ToString():"";}finally{CloseHandle(process);}}
  public static long ShellStyle(long style){return (style|0x80L|0x08000000L)&~0x40000L;}
  public static void ConfigureShellSurface(IntPtr hwnd){long wanted=ShellStyle(GetWindowLong(hwnd,-20).ToInt64());SetWindowLong(hwnd,-20,new IntPtr(wanted));SetWindowPos(hwnd,IntPtr.Zero,0,0,0,0,0x37);int yes=1;DwmSetWindowAttribute(hwnd,11,ref yes,4);DwmSetWindowAttribute(hwnd,12,ref yes,4);if((GetWindowLong(hwnd,-20).ToInt64()&(0x80L|0x08000000L|0x40000L))!=(0x80L|0x08000000L))throw new InvalidOperationException("O Windows não aplicou o comportamento de barra.");}
  public static void MakeClickThrough(IntPtr hwnd){SetWindowLong(hwnd,-20,new IntPtr(GetWindowLong(hwnd,-20).ToInt64()|0x20));}
  public static object ShellSurfaceStatus(IntPtr hwnd){long flags=GetWindowLong(hwnd,-20).ToInt64();return new{ToolWindow=(flags&0x80L)!=0,NoActivate=(flags&0x08000000L)!=0,AppWindow=(flags&0x40000L)!=0,ExtendedStyle=flags};}
  [DllImport("user32.dll")]static extern bool AllowSetForegroundWindow(uint processId);
  public static void AllowForegroundProcess(int pid){AllowSetForegroundWindow((uint)pid);}
  public static void DarkCaption(IntPtr hwnd){int yes=1,color=0x372A20,text=0xF8F0EA;DwmSetWindowAttribute(hwnd,20,ref yes,4);DwmSetWindowAttribute(hwnd,35,ref color,4);DwmSetWindowAttribute(hwnd,36,ref text,4);}
  public static void PlaceSurface(IntPtr hwnd,Rect rect){SetWindowPos(hwnd,IntPtr.Zero,rect.Left,rect.Top,rect.Right-rect.Left,rect.Bottom-rect.Top,0x14);}
  public static string AppKey(string path){try{var key=System.IO.Path.GetFileNameWithoutExtension(path).ToLowerInvariant();return key=="steamwebhelper"?"steam":key;}catch{return path??"";}}
  public static string FriendlyName(string name,string key){switch((key??"").ToLowerInvariant()){case "brave":return "Brave";case "discord":return "Discord";case "explorer":return "Explorador de Arquivos";case "steam":return "Steam";case "chatgpt":return "ChatGPT";case "msedge":return "Microsoft Edge";}return System.Text.RegularExpressions.Regex.Replace(name??"Aplicativo",@"\s+\(\d+\)$","").Trim();}
  public static string ExecutableName(string path){try{string description=FileVersionInfo.GetVersionInfo(path).FileDescription;return FriendlyName(string.IsNullOrWhiteSpace(description)?System.IO.Path.GetFileNameWithoutExtension(path):description,AppKey(path));}catch{return FriendlyName(System.IO.Path.GetFileNameWithoutExtension(path),AppKey(path));}}
  static bool IsExplorerTray(IntPtr hwnd){uint pid;GetWindowThreadProcessId(hwnd,out pid);var title=new StringBuilder(128);GetWindowText(hwnd,title,title.Capacity);return pid!=Process.GetCurrentProcess().Id&&title.ToString()!="FluentDock notification receiver";}
  public static List<IntPtr> AllTaskbars(){var bars=new List<IntPtr>();EnumWindows((h,a)=>{var c=WindowClass(h);uint owner;GetWindowThreadProcessId(h,out owner);if(IsExplorerTray(h)&&(c=="Shell_TrayWnd"||c=="Shell_SecondaryTrayWnd"))bars.Add(h);return true;},IntPtr.Zero);return bars;}
  public static object[] TaskbarSnapshot(){return AllTaskbars().Select(h=>(object)new{Handle=h.ToInt64(),ClassName=WindowClass(h),Visible=IsWindowVisible(h),HasRegion=NativeTrayArea.HasRegion(h),RegionBounds=NativeTrayArea.RegionBounds(h),Monitor=MonitorBounds(h)}).ToArray();}
  public static object WindowGeometry(IntPtr hwnd){Rect r;GetWindowRect(hwnd,out r);var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};GetMonitorInfo(MonitorFromWindow(hwnd,2),ref info);int cloaked;DwmGetWindowAttribute(hwnd,14,out cloaked,4);return new{Bounds=r,WorkArea=info.Work,Dpi=GetDpiForWindow(hwnd),Cloaked=cloaked,Maximized=IsZoomed(hwnd),Style=GetWindowLong(hwnd,-16).ToInt64()};}
  public static object[] TaskbarTree(){var list=new List<object>();foreach(var root in AllTaskbars()){list.Add(new{Handle=root.ToInt64(),Parent=0L,ClassName=WindowClass(root),Geometry=WindowGeometry(root)});EnumChildWindows(root,(h,a)=>{list.Add(new{Handle=h.ToInt64(),Parent=GetParent(h).ToInt64(),ClassName=WindowClass(h),Geometry=WindowGeometry(h)});return true;},IntPtr.Zero);}EnumWindows((h,a)=>{uint pid;GetWindowThreadProcessId(h,out pid);var path=ProcessPath(pid);if(path.EndsWith(@"\FluentDock.exe",StringComparison.OrdinalIgnoreCase))list.Add(new{Handle=h.ToInt64(),Parent=(long)pid,ClassName=WindowClass(h),Geometry=WindowGeometry(h)});return true;},IntPtr.Zero);return list.ToArray();}
  public static bool SameMonitor(Rect a,Rect b){return a.Left==b.Left&&a.Top==b.Top&&a.Right==b.Right&&a.Bottom==b.Bottom;}
  public static Rect MonitorBounds(IntPtr hwnd){var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};GetMonitorInfo(MonitorFromWindow(hwnd,2),ref info);return info.Monitor;}
  public static IntPtr TaskbarOn(Rect monitor){return AllTaskbars().FirstOrDefault(h=>SameMonitor(MonitorBounds(h),monitor));}
  public static List<IntPtr> Taskbars(){var bars=new List<IntPtr>();EnumWindows((h,a)=>{uint owner;GetWindowThreadProcessId(h,out owner);if(IsExplorerTray(h)&&WindowClass(h)=="Shell_TrayWnd")bars.Add(h);return true;},IntPtr.Zero);return bars;}
  public static bool StartMenuActive(){return StartMenuControl.Visible();}
  public static void ObserveStartMenu(){StartMenuControl.Observe();}
  public static void CaptureStartClick(){StartMenuControl.CaptureClick();}
  public static bool StartShouldClose(bool active,bool pointerPending,bool pointerCloses,double elapsed){return StartMenuControl.ShouldClose(active,pointerPending,pointerCloses,elapsed);}
  public static object StartInfo(){return StartMenuControl.Status();}
  public static bool OpenStartMenu(){return StartMenuControl.Click();}
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  public static bool LeftButtonHeld(){return (GetAsyncKeyState(1)&0x8000)!=0;}
  public static bool IsTaskWindow(string cls,long style,long extended,bool owned){if(cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd"||cls=="Progman"||cls=="WorkerW"||cls=="SysDragImage"||cls=="DragDropWnd"||cls=="OperationStatusWindow"||cls=="tooltips_class32"||cls=="#32768"||cls=="ComboLBox"||cls=="Ghost")return false;if((style&0x40000000L)!=0||(extended&0x80L)!=0)return false;bool explicitApp=(extended&0x40000L)!=0;return explicitApp||(!owned&&(extended&0x08000000L)==0);}
  public static List<OpenWindow> Windows(){
   var list=new List<OpenWindow>();int own=Process.GetCurrentProcess().Id;
   EnumWindows((h,a)=>{
    try {
     if(!IsWindowVisible(h))return true;var cls=WindowClass(h);if(!IsTaskWindow(cls,GetWindowLong(h,-16).ToInt64(),GetWindowLong(h,-20).ToInt64(),GetWindow(h,4)!=IntPtr.Zero))return true;

     int cloaked;if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;
     var title=new StringBuilder(1024);if(GetWindowText(h,title,title.Capacity)==0)return true;
     uint pid;GetWindowThreadProcessId(h,out pid);if(pid==own)return true;
     string path=ProcessPath(pid);if(string.IsNullOrWhiteSpace(path))using(var p=Process.GetProcessById((int)pid)){path=p.ProcessName;}
     var key=AppKey(path);IntPtr iconHandle=h;if(key=="shellexperiencehost"||key=="startmenuexperiencehost"||key=="searchhost"||key=="textinputhost")return true;
     if(key=="applicationframehost"){string actual=null;EnumChildWindows(h,(child,arg)=>{uint childPid;GetWindowThreadProcessId(child,out childPid);if(childPid!=0&&childPid!=pid&&WindowClass(child)=="Windows.UI.Core.CoreWindow"){actual=ProcessPath(childPid);if(!string.IsNullOrWhiteSpace(actual)){iconHandle=child;return false;}}return true;},IntPtr.Zero);if(!string.IsNullOrWhiteSpace(actual)){path=actual;key=AppKey(path);}else key+="-"+h.ToInt64();}
     list.Add(new OpenWindow{Handle=h,IconHandle=iconHandle,Title=title.ToString(),Path=path,Key=key,ClassName=cls});
    }catch{}return true;
   },IntPtr.Zero);return list;
  }
  public static bool ShouldMinimize(IntPtr handle,IntPtr foreground){return handle==foreground&&IsWindow(handle)&&!IsIconic(handle);}
  public static void ToggleWindow(OpenWindow window){if(ShouldMinimize(window.Handle,GetForegroundWindow()))ShowWindow(window.Handle,6);else Activate(window);}
  public static void TileWindows(OpenWindow first,OpenWindow second,Rect work){if(!IsWindow(first.Handle)||!IsWindow(second.Handle)||first.Handle==second.Handle)return;int half=(work.Right-work.Left)/2;var windows=new[]{first,second};for(int i=0;i<2;i++){var window=windows[i];if(IsIconic(window.Handle)||IsZoomed(window.Handle))ShowWindow(window.Handle,9);int left=i==0?work.Left:work.Left+half;SetWindowPos(window.Handle,IntPtr.Zero,left,work.Top,i==0?half:work.Right-left,work.Bottom-work.Top,0x14);}Activate(first);}
  public static bool RequestWindowClose(OpenWindow window){if(window==null||!IsWindow(window.Handle))return false;Activate(window);return PostMessage(window.Handle,0x0010,IntPtr.Zero,IntPtr.Zero);}
  public static void MinimizeWindow(OpenWindow window){if(window!=null&&IsWindow(window.Handle))ShowWindow(window.Handle,6);}
  public static void ToggleMinimizeMaximizeWindow(OpenWindow window){if(window==null||!IsWindow(window.Handle))return;if(IsIconic(window.Handle)){ShowWindow(window.Handle,3);SetForegroundWindow(window.Handle);}else ShowWindow(window.Handle,6);}
  public static void ToggleMaximizeWindow(OpenWindow window){if(window==null||!IsWindow(window.Handle))return;ShowWindow(window.Handle,IsZoomed(window.Handle)?9:3);SetForegroundWindow(window.Handle);}
  public static void RoundPreviewWindow(IntPtr hwnd){int rounded=2;DwmSetWindowAttribute(hwnd,33,ref rounded,4);}
  public static void Activate(OpenWindow window){if(!IsWindow(window.Handle))return;if(IsIconic(window.Handle))ShowWindow(window.Handle,9);SetForegroundWindow(window.Handle);}
  public static ImageSource WindowIcon(OpenWindow window){try{IntPtr icon;SendMessageTimeout(window.IconHandle!=IntPtr.Zero?window.IconHandle:window.Handle,0x7F,new IntPtr(1),IntPtr.Zero,2,75,out icon);if(icon==IntPtr.Zero)icon=GetClassLong(window.Handle,-14);if(icon!=IntPtr.Zero){var bmp=Imaging.CreateBitmapSourceFromHIcon(icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());bmp.Freeze();return bmp;}}catch{}return null;}
  public static ImageSource FileIcon(string path){IntPtr large=IntPtr.Zero,small=IntPtr.Zero;try{if(File.Exists(path)&&SHDefExtractIcon(path,0,0,out large,out small,128u|(32u<<16))==0&&large!=IntPtr.Zero){var image=Imaging.CreateBitmapSourceFromHIcon(large,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();return image;}}catch{}finally{if(large!=IntPtr.Zero)DestroyIcon(large);if(small!=IntPtr.Zero)DestroyIcon(small);}ShellFileInfo info;try{if(SHGetFileInfo(path,0,out info,(uint)Marshal.SizeOf(typeof(ShellFileInfo)),0x100)==IntPtr.Zero||info.Icon==IntPtr.Zero)return null;try{var bitmap=Imaging.CreateBitmapSourceFromHIcon(info.Icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());bitmap.Freeze();return bitmap;}finally{DestroyIcon(info.Icon);}}catch{return null;}}
  public static bool CoversMonitor(Rect window,Rect monitor){return window.Left<=monitor.Left+1&&window.Top<=monitor.Top+1&&window.Right>=monitor.Right-1&&window.Bottom>=monitor.Bottom-1&&window.Right>window.Left&&window.Bottom>window.Top;}
  public static bool Fullscreen(){
   var hwnd=GetForegroundWindow();if(hwnd==IntPtr.Zero)return false;var cls=WindowClass(hwnd);if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd")return false;
   uint pid;GetWindowThreadProcessId(hwnd,out pid);if(pid==Process.GetCurrentProcess().Id)return false;
   Rect rect;if(!GetWindowRect(hwnd,out rect))return false;var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};return GetMonitorInfo(MonitorFromWindow(hwnd,2),ref info)&&CoversMonitor(rect,info.Monitor);
  }
  public static bool FullscreenOn(Rect monitor){return SameMonitor(MonitorBounds(GetForegroundWindow()),monitor)&&Fullscreen();}
  public static IntPtr FullscreenCover(Rect monitor){IntPtr result=IntPtr.Zero;uint own=(uint)Process.GetCurrentProcess().Id;var fg=GetForegroundWindow();uint fgPid;GetWindowThreadProcessId(fg,out fgPid);if(fgPid==own&&SameMonitor(MonitorBounds(fg),monitor))return IntPtr.Zero;EnumWindows((h,a)=>{try{uint pid;GetWindowThreadProcessId(h,out pid);if(pid==own||!IsWindowVisible(h)||(GetWindowLong(h,-20).ToInt64()&0x80)!=0||GetWindow(h,4)!=IntPtr.Zero)return true;string cls=WindowClass(h);if(cls=="Progman"||cls=="WorkerW"||cls=="Shell_TrayWnd"||cls=="Shell_SecondaryTrayWnd")return true;int cloaked;if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;if(!SameMonitor(MonitorBounds(h),monitor))return true;Rect box;if(!GetWindowRect(h,out box)||box.Right-box.Left<60||box.Bottom-box.Top<60)return true;if(CoversMonitor(box,monitor))result=h;return false;}catch{return true;}},IntPtr.Zero);return result;}
  public static AppBarData Data(IntPtr hwnd){return new AppBarData{Size=Marshal.SizeOf(typeof(AppBarData)),Window=hwnd};}
  public static uint State(IntPtr hwnd){var d=Data(hwnd);return SHAppBarMessage(4,ref d).ToUInt32();}
  public static void State(IntPtr hwnd,uint value){var d=Data(hwnd);d.Param=new IntPtr(value);SHAppBarMessage(10,ref d);}
  public static void Restore(uint state){var bars=Taskbars();if(bars.Count>0)State(bars[0],state);foreach(var h in AllTaskbars())ShowWindow(h,4);}
  public static void RestoreSelected(uint state,IntPtr native,bool restoreState){var bars=Taskbars();if(restoreState&&bars.Count>0)State(bars[0],state);if(native!=IntPtr.Zero&&IsWindow(native))ShowWindow(native,4);else foreach(var h in AllTaskbars())ShowWindow(h,4);}
 }
 public class TaskbarReplacement : IDisposable {
  IntPtr hwnd,native; uint originalState; bool acquired,disposed,registered,changesState,trayMode; string ready; Process watcher;ShellBridge.Rect monitor;int nativeHeight;
  public bool Active {get{return acquired;}}
  public bool NativeVisible{get{var h=ShellBridge.TaskbarOn(monitor);return h!=IntPtr.Zero&&ShellBridge.IsWindowVisible(h);}}
  public bool NativeTrayActive{get{return trayMode&&acquired;}}
  public int NativeTrayWidth{get{return trayMode?NativeTrayArea.Width(native):0;}}
  public ShellBridge.Rect? NativeTrayBounds{get{return trayMode?NativeTrayArea.Bounds(native):null;}}
  public TaskbarReplacement(IntPtr handle,System.Windows.Forms.Screen screen,uint? baseline=null,bool reserveAll=false,bool nativeTray=false){hwnd=handle;monitor=new ShellBridge.Rect(screen.Bounds.Left,screen.Bounds.Top,screen.Bounds.Right,screen.Bounds.Bottom);var bars=ShellBridge.Taskbars();if(bars.Count==0)throw new InvalidOperationException("Barra nativa não encontrada. Ela não foi alterada.");originalState=baseline??ShellBridge.State(bars[0]);native=ShellBridge.TaskbarOn(monitor);bool nativeSlot=native!=IntPtr.Zero&&(originalState&1)==0;trayMode=nativeTray&&nativeSlot&&screen.Primary&&NativeTrayArea.Width(native)>0;changesState=screen.Primary&&!nativeSlot;registered=!nativeSlot&&(screen.Primary||native==IntPtr.Zero||reserveAll||(originalState&1)!=0);ShellBridge.Rect slot;if(native!=IntPtr.Zero&&ShellBridge.GetWindowRect(native,out slot))nativeHeight=Math.Max(24,Math.Min(120,slot.Bottom-slot.Top));}
  public void Acquire(int height){
   if(disposed||acquired)return;
   ready=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FluentDock","restore-"+Process.GetCurrentProcess().Id+"-"+Guid.NewGuid().ToString("N")+".ready");
   File.WriteAllText(Path.Combine(Path.GetDirectoryName(ready),"native-state.txt"),originalState.ToString());
   if(File.Exists(ready))File.Delete(ready);
   var self=Process.GetCurrentProcess();
   if(trayMode)NativeTrayArea.Capture(native,ready+".region");int flags=(registered?1:0)|(changesState?2:0)|(trayMode?4:0);watcher=Process.Start(new ProcessStartInfo(self.MainModule.FileName,"--watch "+self.Id+" "+self.StartTime.ToUniversalTime().Ticks+" "+hwnd.ToInt64()+" "+originalState+" "+native.ToInt64()+" "+flags+" \""+ready+"\""){UseShellExecute=false,CreateNoWindow=true});
   var timeout=Stopwatch.StartNew();while(!File.Exists(ready)&&timeout.ElapsedMilliseconds<3000){if(watcher.HasExited)break;Thread.Sleep(30);}
   if(!File.Exists(ready))throw new InvalidOperationException("A proteção de restauração não iniciou. A barra do Windows foi preservada.");
   var data=ShellBridge.Data(hwnd);data.Callback=0x8001;
   if(registered&&ShellBridge.SHAppBarMessage(0,ref data)==UIntPtr.Zero)throw new InvalidOperationException("O Windows recusou o registro da barra.");
   acquired=true;
   try{var bars=ShellBridge.Taskbars();if(changesState&&bars.Count>0)ShellBridge.State(bars[0],originalState|1);Reserve(height);HideNative();}catch{Dispose();throw;}
  }
  public ShellBridge.Rect Reserve(int height){
   if(!registered){int slot=nativeHeight>0?nativeHeight:height;return new ShellBridge.Rect(monitor.Left,monitor.Bottom-slot,monitor.Right,monitor.Bottom);}
   var data=ShellBridge.Data(hwnd);data.Edge=3;data.Bounds=new ShellBridge.Rect(monitor.Left,monitor.Bottom-height,monitor.Right,monitor.Bottom);
   ShellBridge.SHAppBarMessage(2,ref data);data.Bounds.Top=data.Bounds.Bottom-height;ShellBridge.SHAppBarMessage(3,ref data);return data.Bounds;
  }
  public void HideNative(bool fullscreen=false){if(!acquired||disposed)return;native=ShellBridge.TaskbarOn(monitor);if(trayMode&&!fullscreen&&NativeTrayArea.Show(native))return;if(native!=IntPtr.Zero&&ShellBridge.IsWindowVisible(native))ShellBridge.ShowWindow(native,0);}
  public void Dispose(){if(disposed)return;disposed=true;if(acquired){if(registered){var data=ShellBridge.Data(hwnd);ShellBridge.SHAppBarMessage(1,ref data);}if(trayMode)NativeTrayArea.Restore(native,ready+".region");ShellBridge.RestoreSelected(originalState,native,changesState);acquired=false;}if(ready!=null){try{File.WriteAllText(ready+".released","restored");}catch{}}if(watcher!=null)watcher.Dispose();}
  public static void Watch(string[] args){
   int id,flags;long ticks,handle,nativeHandle;uint original;if(args.Length!=8||!int.TryParse(args[1],out id)||!long.TryParse(args[2],out ticks)||!long.TryParse(args[3],out handle)||!uint.TryParse(args[4],out original)||!long.TryParse(args[5],out nativeHandle)||!int.TryParse(args[6],out flags))return;
   Process parent;try{parent=Process.GetProcessById(id);if(parent.StartTime.ToUniversalTime().Ticks!=ticks){parent.Dispose();return;}}catch{return;}
   bool released=false;
   try{File.WriteAllText(args[7],"ready");using(parent){while(!parent.WaitForExit(250)){if(File.Exists(args[7]+".released")){released=true;break;}}}if(File.Exists(args[7]+".released"))released=true;}catch{}
   try{if(!released){if((flags&1)!=0){var data=ShellBridge.Data(new IntPtr(handle));ShellBridge.SHAppBarMessage(1,ref data);}if((flags&4)!=0)NativeTrayArea.Restore(new IntPtr(nativeHandle),args[7]+".region");ShellBridge.RestoreSelected(original,new IntPtr(nativeHandle),(flags&2)!=0);TrayBridge.AnnounceTaskbar();}}catch{}finally{try{File.Delete(args[7]);File.Delete(args[7]+".released");File.Delete(args[7]+".region");}catch{}}
  }
 }
}
