using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace BifrostBar {
 // One snapshot and one event stream for all monitors. No window contents are read.
 public static class WindowTracker {
  delegate void EventCallback(IntPtr hook,uint code,IntPtr hwnd,int objectId,int childId,uint thread,uint time);
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,EventCallback callback,uint process,uint thread,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  static readonly List<IntPtr> hooks=new List<IntPtr>();
  static readonly Dictionary<IntPtr,DateTime> firstSeen=new Dictionary<IntPtr,DateTime>();
  static readonly Dictionary<IntPtr,long> windowOrder=new Dictionary<IntPtr,long>();
  static long nextOrder;
  static EventCallback callback;
  static DispatcherTimer coalesce;
  static Action<List<OpenWindow>> changed;
  static List<OpenWindow> snapshot=new List<OpenWindow>();
  static DateTime updated=DateTime.MinValue;
  static string signature="";
  public static long Revision{get;private set;}
  public static int HookCount{get{return hooks.Count;}}
  public static List<OpenWindow> Current(){if(updated==DateTime.MinValue)Refresh();return snapshot.ToList();}
  public static void Start(Action<List<OpenWindow>> publish){changed=publish;if(hooks.Count>0){publish(Current());return;}callback=(hook,code,hwnd,obj,child,thread,time)=>{if(hwnd!=IntPtr.Zero&&(code==3||(obj==0&&child==0)))Schedule();};coalesce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};coalesce.Tick+=(s,e)=>{coalesce.Stop();Refresh();};foreach(var range in new[]{new uint[]{3,3,0},new uint[]{0x8000,0x8003,2},new uint[]{0x800b,0x800c,2}}){var hook=SetWinEventHook(range[0],range[1],IntPtr.Zero,callback,0,0,range[2]);if(hook!=IntPtr.Zero)hooks.Add(hook);}Refresh();publish(Current());}
  static void Schedule(){if(coalesce==null)return;var dispatcher=coalesce.Dispatcher;if(!dispatcher.CheckAccess()){dispatcher.BeginInvoke(new Action(Schedule));return;}if(!coalesce.IsEnabled)coalesce.Start();}
  public static void EnsureFresh(){if((DateTime.UtcNow-updated).TotalMilliseconds>=800)Refresh();}
  static void Refresh(){var candidates=ShellBridge.Windows();var now=DateTime.UtcNow;bool initial=updated==DateTime.MinValue,pending=false;var visible=new HashSet<IntPtr>(candidates.Select(w=>w.Handle));foreach(var handle in firstSeen.Keys.Where(h=>!visible.Contains(h)).ToArray()){firstSeen.Remove(handle);windowOrder.Remove(handle);}var stable=new List<OpenWindow>();foreach(var window in candidates){DateTime seen;if(!firstSeen.TryGetValue(window.Handle,out seen)){seen=now;firstSeen[window.Handle]=seen;windowOrder[window.Handle]=++nextOrder;}if(initial||(now-seen).TotalMilliseconds>=120)stable.Add(window);else pending=true;}stable=stable.OrderBy(w=>windowOrder[w.Handle]).ToList();snapshot=stable;updated=now;string next=ShellBridge.GetForegroundWindow()+"|"+string.Join("|",stable.Select(w=>{var screen=ShellBridge.MonitorBounds(w.Handle);return w.Handle+":"+w.Key+":"+w.Title+":"+screen.Left+":"+screen.Top;}));if(next!=signature){signature=next;Revision++;if(changed!=null)changed(snapshot.ToList());}if(pending)Schedule();}
  public static void Stop(){foreach(var hook in hooks)UnhookWinEvent(hook);hooks.Clear();if(coalesce!=null){coalesce.Stop();coalesce=null;}callback=null;changed=null;updated=DateTime.MinValue;firstSeen.Clear();windowOrder.Clear();snapshot.Clear();signature="";}
 }
 public partial class Dock {
  static void VerifyTaskWindowFilters(){foreach(string cls in new[]{"SysDragImage","DragDropWnd","OperationStatusWindow","tooltips_class32","#32768"})if(ShellBridge.IsTaskWindow(cls,0,0,false))throw new Exception("Janela transitória aceita: "+cls);if(!ShellBridge.IsTaskWindow("CabinetWClass",0,0,false)||!ShellBridge.IsTaskWindow("Chrome_WidgetWin_1",0,0,false)||ShellBridge.IsTaskWindow("Temporary",0,0x08000000,false)||!ShellBridge.IsTaskWindow("#32770",0,0x40000,true))throw new Exception("Regressão na seleção de janelas da barra.");}
  bool forceWindowRefresh;
  static void StartWindowTracking(){WindowTracker.Start(windows=>{foreach(var bar in displays.Where(d=>!d.quitting).ToArray()){if(!bar.openWindows.Select(w=>w.Handle.ToInt64()).OrderBy(h=>h).SequenceEqual(windows.Select(w=>w.Handle.ToInt64()).OrderBy(h=>h)))bar.forceWindowRefresh=true;bar.openWindows=windows.ToList();bar.rebuildPending=true;bar.Rebuild();}});}
 }
}
