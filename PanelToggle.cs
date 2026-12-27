using System;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.ComponentModel;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Runtime.InteropServices;

namespace BifrostBar {
 public partial class Dock {
  FrameworkElement dismissedPanelAnchor;
  long dismissedPanelAt;

  // StaysOpen=false closes a popup on the outside mouse-down, before the
  // anchor receives Click on mouse-up. Closed may arrive after mouse-up,
  // so the current button state/input message cannot identify that click.
  // Suppress its single Click only; explicit closes never set this guard.
  void RememberPanelDismiss(FrameworkElement anchor){
   if(anchor==null)return;
   var cursor=System.Windows.Forms.Cursor.Position;
   if(!anchor.IsVisible||anchor.ActualWidth<=0||anchor.ActualHeight<=0)return;
   var first=anchor.PointToScreen(new Point(0,0));
   var last=anchor.PointToScreen(new Point(anchor.ActualWidth,anchor.ActualHeight));
   if(cursor.X<first.X||cursor.X>=last.X||cursor.Y<first.Y||cursor.Y>=last.Y)return;
   dismissedPanelAnchor=anchor;dismissedPanelAt=Stopwatch.GetTimestamp();
  }
  bool ConsumePanelDismiss(FrameworkElement anchor){
   if(anchor==null||dismissedPanelAnchor!=anchor)return false;
   bool samePress=(Stopwatch.GetTimestamp()-dismissedPanelAt)/(double)Stopwatch.Frequency<.75;
   dismissedPanelAnchor=null;
   return samePress;
  }
  void ObservePanelClose(FrameworkElement panel,DependencyProperty property,FrameworkElement anchor,Action cleanup){
   PopupOutsideClick outside=null;
   var popup=panel as Popup;
   if(popup!=null)popup.Opened+=(s,e)=>{if(popup.IsOpen&&popup.Child!=null)outside=new PopupOutsideClick(popup.Child,()=>{if(popup.IsOpen)popup.IsOpen=false;});};
   // Closed is dispatched after the popup window is destroyed and can be
   // later than the anchor's Click. Observe IsOpen synchronously instead.
   var descriptor=DependencyPropertyDescriptor.FromProperty(property,panel.GetType());
   EventHandler changed=null;
   changed=(s,e)=>{
    if((bool)panel.GetValue(property))return;
    descriptor.RemoveValueChanged(panel,changed);
    if(outside!=null){outside.Dispose();outside=null;}
    if(!(panel.Tag is bool))RememberPanelDismiss(anchor);
    if(cleanup!=null)cleanup();
   };
   descriptor.AddValueChanged(panel,changed);
  }
  void ToggleOptions(){
   CloseSystemPanel();if(dockMenu!=null)dockMenu.IsOpen=false;
   if(options!=null&&options.IsVisible&&options.WindowState!=WindowState.Minimized){options.Close();return;}
   ShowOptions();
  }
 }
 // Observe clicks without swallowing them, including clicks in another process.
 // Registered only while a popup is open; no mouse events are stored.
 internal sealed class PopupOutsideClick:IDisposable {
  delegate IntPtr MouseHook(int code,IntPtr message,IntPtr data);
  [StructLayout(LayoutKind.Sequential)]struct PixelPoint {public int X,Y;}
  [StructLayout(LayoutKind.Sequential)]struct PixelRect {public int Left,Top,Right,Bottom;}
  [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int kind,MouseHook callback,IntPtr module,uint thread);
  [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr window,out PixelRect rect);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
  IntPtr hook,window;
  MouseHook callback;
  bool pending,disposed;
  internal PopupOutsideClick(UIElement child,Action close){
   var source=PresentationSource.FromVisual(child) as HwndSource;if(source==null)return;window=source.Handle;
   callback=(code,message,data)=>{
    int msg=message.ToInt32();
    if(code>=0&&!pending&&!disposed&&(msg==0x201||msg==0x204||msg==0x207||msg==0x20b)){
     var point=(PixelPoint)Marshal.PtrToStructure(data,typeof(PixelPoint));CheckPoint(child,close,point.X,point.Y);
    }
    return CallNextHookEx(hook,code,message,data);
   };
   hook=SetWindowsHookEx(14,callback,GetModuleHandle(null),0);
  }
  void CheckPoint(UIElement child,Action close,int x,int y){
   if(pending||disposed)return;PixelRect rect;
   if(GetWindowRect(window,out rect)&&!Contains(rect.Left,rect.Top,rect.Right,rect.Bottom,x,y)){
    pending=true;child.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,new Action(()=>{if(!disposed)close();}));
   }
  }
  internal static void Check(){
   var parameters=new HwndSourceParameters("BifrostBar popup dismissal test"){WindowStyle=0,PositionX=-10000,PositionY=-10000,Width=100,Height=100};
   using(var source=new HwndSource(parameters)){
    var child=new Border();source.RootVisual=child;int closed=0;Action close=()=>closed++;
    var observer=new PopupOutsideClick(child,close);
    try{
     if(observer.hook==IntPtr.Zero)throw new InvalidOperationException("Observador de clique fora indisponível.");
     PixelRect rect;if(!GetWindowRect(source.Handle,out rect))throw new InvalidOperationException("Painel de teste indisponível.");
     observer.CheckPoint(child,close,rect.Left,rect.Top);if(observer.pending)throw new InvalidOperationException("Clique dentro fechou o painel.");
     observer.CheckPoint(child,close,rect.Right+1,rect.Bottom+1);observer.CheckPoint(child,close,rect.Right+2,rect.Bottom+2);
     var frame=new System.Windows.Threading.DispatcherFrame();child.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Background,new Action(()=>frame.Continue=false));System.Windows.Threading.Dispatcher.PushFrame(frame);
     if(closed!=1)throw new InvalidOperationException("Clique fora não fechou uma única vez.");
    }finally{observer.Dispose();}
    if(observer.hook!=IntPtr.Zero)throw new InvalidOperationException("Observador permaneceu após fechar o painel.");
   }
  }
  internal static bool Contains(int left,int top,int right,int bottom,int x,int y){return x>=left&&x<right&&y>=top&&y<bottom;}
  public void Dispose(){if(disposed)return;disposed=true;if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}callback=null;}
 }
}
