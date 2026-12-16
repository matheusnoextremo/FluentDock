using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BifrostBar {
 public sealed class NativeTrayIcon {
  public string Id,Path,Title;public IntPtr Owner;public uint Uid,Callback,Version;public ImageSource Image;
 }
 // A hidden notification receiver. Icon registrations also go to Explorer;
 // rendering stays in our WPF bar, and callbacks stay in the owning application.
 public static class TrayBridge {
  const string ClassName="Shell_TrayWnd";
  static IntPtr host,explorer,module;
  static WndProc procedure;
  static DispatcherTimer monitor;
  static uint probeMessage;
  static readonly Dictionary<string,NativeTrayIcon> icons=new Dictionary<string,NativeTrayIcon>();
  public static int Revision{get;private set;}
  public static string Error="";
  delegate IntPtr WndProc(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp);
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct WindowClass {public uint Style;public WndProc Procedure;public int ClassExtra,WindowExtra;public IntPtr Instance,Icon,Cursor,Background;public string Menu,Name;}
  [StructLayout(LayoutKind.Sequential)]struct CopyData {public IntPtr Kind;public int Size;public IntPtr Data;}
  // Shell_NotifyIcon's cross-process payload uses 32-bit USER handles on x64 too.
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct IconData {public uint Size,Owner,Uid,Flags,Callback,Icon;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;public uint State,StateMask;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;public uint Version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string InfoTitle;public uint InfoFlags;public Guid Guid;public uint Balloon;}
  [StructLayout(LayoutKind.Sequential)]struct Packet {public uint Magic,Command;public IconData Icon;}
  [StructLayout(LayoutKind.Sequential)]struct Point {public int X,Y;}
  [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern ushort RegisterClass(ref WindowClass cls);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool UnregisterClass(string cls,IntPtr module);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr CreateWindowEx(uint ex,string cls,string title,uint style,int x,int y,int w,int h,IntPtr parent,IntPtr menu,IntPtr module,IntPtr param);
  [DllImport("user32.dll")]static extern bool DestroyWindow(IntPtr hwnd);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr DefWindowProc(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterWindowMessage(string name);
  [DllImport("user32.dll")]static extern bool SendNotifyMessage(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp,uint flags,uint timeout,out IntPtr result);
  [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
  [DllImport("user32.dll")]static extern bool AllowSetForegroundWindow(uint pid);
  [DllImport("user32.dll")]static extern bool GetCursorPos(out Point point);
  [DllImport("user32.dll")]static extern IntPtr CopyIcon(IntPtr icon);
  [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
  public static void AnnounceTaskbar(){uint message=RegisterWindowMessage("TaskbarCreated");if(message!=0)SendNotifyMessage(new IntPtr(0xffff),message,IntPtr.Zero,IntPtr.Zero);}
  public static void Start(){if(host!=IntPtr.Zero)return;try{explorer=ShellBridge.Taskbars().FirstOrDefault();if(explorer==IntPtr.Zero)throw new InvalidOperationException("Explorer não encontrado.");module=Marshal.GetHINSTANCE(typeof(TrayBridge).Module);procedure=Receive;var cls=new WindowClass{Procedure=procedure,Instance=module,Name=ClassName};if(RegisterClass(ref cls)==0)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());host=CreateWindowEx(0x08000088,ClassName,"BifrostBar notification receiver",unchecked((uint)0x80000000),0,0,1,1,IntPtr.Zero,IntPtr.Zero,module,IntPtr.Zero);if(host==IntPtr.Zero)throw new InvalidOperationException("Receptor de notificações indisponível.");probeMessage=RegisterWindowMessage("BifrostBar.TrayProtocolProbe");Raise();AnnounceTaskbar();monitor=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};monitor.Tick+=(s,e)=>{if(FindWindow(ClassName,null)!=host)Raise();};monitor.Start();Error="";}catch(Exception ex){Error=ex.Message;Stop();}}
  static void Raise(){if(host!=IntPtr.Zero)SetWindowPos(host,new IntPtr(-1),0,0,0,0,0x13);}
  public static void Stop(){if(monitor!=null){monitor.Stop();monitor=null;}bool active=host!=IntPtr.Zero;if(active){DestroyWindow(host);host=IntPtr.Zero;UnregisterClass(ClassName,module);}icons.Clear();Revision++;if(active)AnnounceTaskbar();}
  static IntPtr Forward(uint message,IntPtr wp,IntPtr lp){if(!ShellBridge.IsWindow(explorer))explorer=ShellBridge.Taskbars().FirstOrDefault();if(explorer==IntPtr.Zero)return IntPtr.Zero;IntPtr result;return SendMessageTimeout(explorer,message,wp,lp,2,300,out result)!=IntPtr.Zero?result:IntPtr.Zero;}
  static IntPtr Receive(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp){try{if(message==probeMessage&&probeMessage!=0){var probe=icons.Values.FirstOrDefault(i=>i.Owner==wp&&i.Title=="BifrostBar callback probe");if(probe!=null&&ShellBridge.AppKey(probe.Path)=="bifrostbar")return OpenContext(probe.Id)?new IntPtr(1):IntPtr.Zero;return IntPtr.Zero;}if(message==0x4a&&lp!=IntPtr.Zero){var copy=(CopyData)Marshal.PtrToStructure(lp,typeof(CopyData));if(copy.Kind.ToInt64()==1&&copy.Size>=32&&copy.Size<=65536&&copy.Data!=IntPtr.Zero){int size=Marshal.SizeOf(typeof(Packet));IntPtr padded=Marshal.AllocHGlobal(size);try{var bytes=new byte[size];Marshal.Copy(copy.Data,bytes,0,Math.Min(size,copy.Size));Marshal.Copy(bytes,0,padded,size);var packet=(Packet)Marshal.PtrToStructure(padded,typeof(Packet));Capture(packet.Command,packet.Icon);}finally{Marshal.FreeHGlobal(padded);}}return Forward(message,wp,lp);}if(message>=0x400||message==0x1c||message==0x111||message==0x112||message==0x312)return Forward(message,wp,lp);}catch(Exception ex){Error=ex.Message;}return DefWindowProc(hwnd,message,wp,lp);}
  static void Capture(uint command,IconData data){var owner=new IntPtr((long)data.Owner);string id=data.Guid!=Guid.Empty?"g:"+data.Guid:"w:"+data.Owner+":"+data.Uid;NativeTrayIcon icon;if(!icons.TryGetValue(id,out icon))icon=icons.Values.FirstOrDefault(i=>i.Owner==owner&&i.Uid==data.Uid);if(command==2){if(icon!=null){icons.Remove(icon.Id);Revision++;}return;}if(command==3)return;if(icon==null){if(command!=0&&command!=1)return;if(!ShellBridge.IsWindow(owner))return;uint pid;GetWindowThreadProcessId(owner,out pid);string path=ShellBridge.ProcessPath(pid);if(pid==System.Diagnostics.Process.GetCurrentProcess().Id)return;icon=new NativeTrayIcon{Id=id,Owner=owner,Uid=data.Uid,Path=path,Title=ShellBridge.ExecutableName(path)};icons[id]=icon;}if(command==4){icon.Version=data.Version;return;}if((data.Flags&1)!=0)icon.Callback=data.Callback;if((data.Flags&4)!=0&&!string.IsNullOrWhiteSpace(data.Tip))icon.Title=data.Tip;if((data.Flags&2)!=0&&data.Icon!=0){IntPtr copied=CopyIcon(new IntPtr((long)data.Icon));if(copied!=IntPtr.Zero)try{var image=Imaging.CreateBitmapSourceFromHIcon(copied,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());image.Freeze();icon.Image=image;}finally{DestroyIcon(copied);}}Revision++;}
  public static NativeTrayIcon[] Current(){return icons.Values.Where(i=>ShellBridge.IsWindow(i.Owner)&&i.Callback!=0).OrderBy(i=>i.Title,StringComparer.CurrentCultureIgnoreCase).ToArray();}
  public static NativeTrayIcon Find(string id){NativeTrayIcon icon;return id!=null&&icons.TryGetValue(id,out icon)&&ShellBridge.IsWindow(icon.Owner)?icon:null;}
  static void Send(NativeTrayIcon icon,uint message,Point cursor){long position=unchecked((uint)((cursor.X&0xffff)|((cursor.Y&0xffff)<<16)));IntPtr wp=icon.Version>3?new IntPtr(position):new IntPtr(icon.Uid);long lp=icon.Version>3?((long)(icon.Uid&0xffff)<<16)|message:message;PostMessage(icon.Owner,icon.Callback,wp,new IntPtr(lp));}
  public static bool OpenContext(string id){var icon=Find(id);if(icon==null||icon.Callback==0)return false;Point cursor;GetCursorPos(out cursor);uint pid;GetWindowThreadProcessId(icon.Owner,out pid);AllowSetForegroundWindow(pid);Send(icon,0x204,cursor);Send(icon,0x205,cursor);if(icon.Version>=3)Send(icon,0x7b,cursor);return true;}
 }
}
