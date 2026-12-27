using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace BifrostBar {
 internal static class MacCaption {
  internal static Button Dot(Color color,string name,Action click){
   var dot=new Border{Width=12,Height=12,CornerRadius=new CornerRadius(6),Background=new SolidColorBrush(color),BorderBrush=new SolidColorBrush(Color.FromArgb(40,0,0,0)),BorderThickness=new Thickness(1)};
   var button=new Button{Width=26,Height=26,Content=dot,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),Cursor=Cursors.Hand,ToolTip=name};
   AutomationProperties.SetName(button,name);AutomationProperties.SetHelpText(button,name);WindowChrome.SetIsHitTestVisibleInChrome(button,true);
   var template=new ControlTemplate(typeof(Button));var face=new FrameworkElementFactory(typeof(Border));face.Name="Face";face.SetValue(Border.BackgroundProperty,Brushes.Transparent);face.SetValue(Border.CornerRadiusProperty,new CornerRadius(6));face.SetValue(Border.BorderBrushProperty,Brushes.Transparent);face.SetValue(Border.BorderThicknessProperty,new Thickness(1));
   var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);face.AppendChild(content);template.VisualTree=face;
   var focus=new Trigger{Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(141,208,236)),"Face"));template.Triggers.Add(focus);button.Template=template;
   var brush=(SolidColorBrush)dot.Background;var light=Color.FromRgb((byte)(color.R+(255-color.R)*.22),(byte)(color.G+(255-color.G)*.22),(byte)(color.B+(255-color.B)*.22));
   button.MouseEnter+=(s,e)=>{if(SystemParameters.ClientAreaAnimation)brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(light,TimeSpan.FromMilliseconds(110)));else brush.Color=light;};
   button.MouseLeave+=(s,e)=>{if(SystemParameters.ClientAreaAnimation)brush.BeginAnimation(SolidColorBrush.ColorProperty,new ColorAnimation(color,TimeSpan.FromMilliseconds(140)));else brush.Color=color;};
   button.IsEnabledChanged+=(s,e)=>button.Opacity=button.IsEnabled?1:.35;button.Click+=(s,e)=>{e.Handled=true;click();};return button;
  }
  internal static StackPanel Buttons(Action close,Action maximize,Action minimize,out Button yellow,out Button blue){
   var panel=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,8,0)};
   blue=Dot(Color.FromRgb(95,163,244),"Minimizar janela",minimize);panel.Children.Add(blue);
   yellow=Dot(Color.FromRgb(255,190,66),"Maximizar ou restaurar",maximize);panel.Children.Add(yellow);
   panel.Children.Add(Dot(Color.FromRgb(255,96,92),"Fechar janela",close));return panel;
  }
  internal static Brush Surface(bool light){return new LinearGradientBrush(light?Color.FromRgb(248,249,252):Color.FromRgb(45,53,65),light?Color.FromRgb(233,237,243):Color.FromRgb(30,37,47),90);}
  internal static Border Header(string title,Action close,Action maximize,Action minimize,bool light,out Button yellow,out Button blue){
   var grid=new Grid();grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(102)});grid.ColumnDefinitions.Add(new ColumnDefinition());grid.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(102)});
   var controls=Buttons(close,maximize,minimize,out yellow,out blue);Grid.SetColumn(controls,2);grid.Children.Add(controls);
   var text=new TextBlock{Text=title,FontFamily=new FontFamily("Segoe UI"),FontSize=12,FontWeight=FontWeights.SemiBold,Foreground=light?new SolidColorBrush(Color.FromRgb(39,48,60)):new SolidColorBrush(Color.FromRgb(233,239,247)),TextTrimming=TextTrimming.CharacterEllipsis,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};Grid.SetColumn(text,1);grid.Children.Add(text);
   return new Border{Background=Surface(light),BorderBrush=new SolidColorBrush(light?Color.FromArgb(55,77,90,110):Color.FromArgb(50,180,201,222)),BorderThickness=new Thickness(0,0,0,1),Child=grid};
  }
 }

 // Own WPF windows use WindowChrome, retaining native resize and caption gestures.
 internal static class MacOwnFrame {
  internal static void Apply(Window window,bool enabled){
   var wrapper=window.Content as Grid;
   if(wrapper==null||!(wrapper.Tag is OwnFrame)){
    if(!enabled)return;var body=window.Content as UIElement;if(body==null)return;window.Content=null;
    var state=new OwnFrame{OriginalStyle=window.WindowStyle,Body=body};
    wrapper=new Grid{Tag=state};wrapper.RowDefinitions.Add(new RowDefinition{Height=new GridLength(36)});wrapper.RowDefinitions.Add(new RowDefinition());
    Button yellow,blue;state.Header=MacCaption.Header(window.Title,window.Close,()=>window.WindowState=window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized,()=>window.WindowState=WindowState.Minimized,false,out yellow,out blue);
    wrapper.Children.Add(state.Header);Grid.SetRow(body,1);wrapper.Children.Add(body);window.Content=wrapper;
   }
   var frame=wrapper.Tag as OwnFrame;if(frame==null)return;
   if(enabled){window.WindowStyle=WindowStyle.None;wrapper.RowDefinitions[0].Height=new GridLength(36);frame.Header.Visibility=Visibility.Visible;WindowChrome.SetWindowChrome(window,new WindowChrome{CaptionHeight=36,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(10),UseAeroCaptionButtons=false});}
   else{WindowChrome.SetWindowChrome(window,null);window.WindowStyle=frame.OriginalStyle;wrapper.RowDefinitions[0].Height=new GridLength(0);frame.Header.Visibility=Visibility.Collapsed;}
  }
  sealed class OwnFrame {internal WindowStyle OriginalStyle;internal UIElement Body;internal Border Header;}
 }

 internal sealed class CaptionTarget {
  internal IntPtr Handle;
  internal ShellBridge.Rect Bounds;
  internal bool CanMaximize,CanMinimize;
  internal bool ControlsOnly;
  internal string Title,Process;
 }

 internal static class CaptionNative {
  [StructLayout(LayoutKind.Sequential)]struct PixelPoint {internal int X,Y;}
  [StructLayout(LayoutKind.Sequential)]struct TitleInfo {internal int Size;internal ShellBridge.Rect Bounds;[MarshalAs(UnmanagedType.ByValArray,SizeConst=6)]internal uint[] State;}
  [DllImport("user32.dll")]static extern bool GetTitleBarInfo(IntPtr hwnd,ref TitleInfo info);
  [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr hwnd,ref PixelPoint point);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint process);
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern IntPtr GetStyle(IntPtr hwnd,int index);
  [DllImport("user32.dll",EntryPoint="SetWindowLongPtrW")]static extern IntPtr SetStyle(IntPtr hwnd,int index,IntPtr value);
  [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr hwnd,uint command);
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr hwnd);
  [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr hwnd);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int count);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,StringBuilder text,int count);
  [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp);
  [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr hwnd);
  [DllImport("user32.dll")]static extern bool GetCursorPos(out PixelPoint point);
  [DllImport("user32.dll")]static extern bool ReleaseCapture();
  [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr hwnd);
  [DllImport("kernel32.dll")]static extern IntPtr OpenProcess(uint access,bool inherit,uint process);
  [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
  [DllImport("advapi32.dll",SetLastError=true)]static extern bool GetTokenInformation(IntPtr token,int kind,out int value,int size,out int returned);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int width,int height,uint flags);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out ShellBridge.Rect rect,int size);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr hwnd,int attribute,out int value,int size);
  internal static bool StandardFrame(long style,long extended,int height,double scale){return (style&0x00c00000)==0x00c00000&&(style&0x00080000)!=0&&(style&0x40000000)==0&&(extended&0x00000080)==0&&(extended&0x08000000)==0&&height>=18*scale&&height<=58*scale;}
  internal static bool CustomFrameApp(string process,string cls){return process=="explorer"&&cls=="CabinetWClass";}
  static DateTime surfaceUpdated;static Color captionColor;
  internal static Brush CaptionSurface(IntPtr hwnd,bool light){
   int native;if(DwmGetWindowAttribute(hwnd,35,out native,4)==0&&unchecked((uint)native)<0xfffffffe)return new SolidColorBrush(Color.FromRgb((byte)native,(byte)(native>>8),(byte)(native>>16)));
   if((DateTime.UtcNow-surfaceUpdated).TotalSeconds>3){captionColor=Color.FromRgb(32,32,32);try{using(var theme=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")){if(theme!=null&&Convert.ToInt32(theme.GetValue("AppsUseLightTheme",0))!=0)captionColor=Color.FromRgb(249,249,249);}using(var dwm=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM")){if(dwm!=null&&Convert.ToInt32(dwm.GetValue("ColorPrevalence",0))!=0){uint color=unchecked((uint)Convert.ToInt32(dwm.GetValue("AccentColor",0)));captionColor=Color.FromRgb((byte)color,(byte)(color>>8),(byte)(color>>16));}}}catch{}surfaceUpdated=DateTime.UtcNow;}
   return new SolidColorBrush(light?Color.FromRgb(249,249,249):captionColor);
  }
  static bool OrdinaryProcess(uint pid){var process=OpenProcess(0x1000,false,pid);if(process==IntPtr.Zero)return false;IntPtr token=IntPtr.Zero;try{if(!OpenProcessToken(process,8,out token))return false;int elevated,returned;return GetTokenInformation(token,20,out elevated,4,out returned)&&elevated==0;}finally{if(token!=IntPtr.Zero)CloseHandle(token);CloseHandle(process);}}
  internal static string GeometryCheck(IntPtr hwnd){var info=new TitleInfo{Size=Marshal.SizeOf(typeof(TitleInfo)),State=new uint[6]};bool found=GetTitleBarInfo(hwnd,ref info);var point=new PixelPoint();ClientToScreen(hwnd,ref point);ShellBridge.Rect rect;DwmGetWindowAttribute(hwnd,9,out rect,Marshal.SizeOf(typeof(ShellBridge.Rect)));ShellBridge.Rect buttons;DwmGetWindowAttribute(hwnd,5,out buttons,Marshal.SizeOf(typeof(ShellBridge.Rect)));var cls=new StringBuilder(256);GetClassName(hwnd,cls,cls.Capacity);return "class="+cls+"; buttons="+buttons.Left+","+buttons.Top+","+buttons.Right+","+buttons.Bottom+"; visible="+ShellBridge.IsWindowVisible(hwnd)+"; owner="+GetWindow(hwnd,4)+"; style="+GetStyle(hwnd,-16).ToInt64().ToString("x")+"; extended="+GetStyle(hwnd,-20).ToInt64().ToString("x")+"; title="+found+"/"+info.State[0]+"/"+info.State[5]+"; frame="+rect.Left+","+rect.Top+","+rect.Right+","+rect.Bottom+"; client="+point.Y+"; caption="+info.Bounds.Top+","+info.Bounds.Bottom;}
  internal static CaptionTarget Inspect(IntPtr hwnd,bool allowOwn=false){
   if(hwnd==IntPtr.Zero||!ShellBridge.IsWindow(hwnd)||!ShellBridge.IsWindowVisible(hwnd)||IsIconic(hwnd))return null;
   uint pid;GetWindowThreadProcessId(hwnd,out pid);if(!allowOwn&&(pid==(uint)Process.GetCurrentProcess().Id||!OrdinaryProcess(pid)))return null;
   if(GetWindow(hwnd,4)!=IntPtr.Zero)return null;int cloaked;if(DwmGetWindowAttribute(hwnd,14,out cloaked,4)==0&&cloaked!=0)return null;
   var cls=new StringBuilder(256);GetClassName(hwnd,cls,cls.Capacity);if(cls.ToString()=="#32770"||cls.ToString()=="Shell_TrayWnd"||cls.ToString()=="Progman")return null;
   var info=new TitleInfo{Size=Marshal.SizeOf(typeof(TitleInfo)),State=new uint[6]};bool titleAvailable=GetTitleBarInfo(hwnd,ref info)&&(info.State[0]&0x18000)==0&&(info.State[5]&1)==0;
   var point=new PixelPoint();if(!ClientToScreen(hwnd,ref point))return null;
   ShellBridge.Rect frame;if(DwmGetWindowAttribute(hwnd,9,out frame,Marshal.SizeOf(typeof(ShellBridge.Rect)))!=0&&!ShellBridge.GetWindowRect(hwnd,out frame))return null;
   double scale=Math.Max(96,GetDpiForWindow(hwnd))/96.0;long style=GetStyle(hwnd,-16).ToInt64(),extended=GetStyle(hwnd,-20).ToInt64();
   var process=ShellBridge.AppKey(ShellBridge.ProcessPath(pid));bool compact=CustomFrameApp(process,cls.ToString());if(process=="brave"||process=="chrome"||process=="msedge"||process=="firefox")return null;ShellBridge.Rect bounds;
   if(compact){
    if((style&0x00c80000)!=0x00c80000||(extended&0x08000080)!=0||frame.Right-frame.Left<260*scale)return null;
    var monitor=ShellBridge.MonitorBounds(hwnd);if(!IsZoomed(hwnd)&&frame.Left<=monitor.Left&&frame.Top<=monitor.Top&&frame.Right>=monitor.Right&&frame.Bottom>=monitor.Bottom)return null;
    ShellBridge.Rect buttons,window;if(DwmGetWindowAttribute(hwnd,5,out buttons,Marshal.SizeOf(typeof(ShellBridge.Rect)))!=0||!ShellBridge.GetWindowRect(hwnd,out window))return null;
    int width=buttons.Right-buttons.Left,height=buttons.Bottom-buttons.Top;
    if(width<78*scale||width>200*scale||height<18*scale||height>48*scale||buttons.Left<0||buttons.Top<0||buttons.Right>window.Right-window.Left+2)return null;
    bounds=new ShellBridge.Rect(window.Left+buttons.Left,window.Top+buttons.Top,window.Left+buttons.Right,window.Top+buttons.Bottom);
    bounds=new ShellBridge.Rect(Math.Max(frame.Left,bounds.Left),Math.Max(frame.Top,bounds.Top),Math.Min(frame.Right,bounds.Right),Math.Min(frame.Bottom,bounds.Bottom));
    if(bounds.Right-bounds.Left<78*scale||bounds.Bottom-bounds.Top<18*scale||bounds.Bottom>frame.Top+58*scale)return null;
   }else{
    if(!titleAvailable||!StandardFrame(style,extended,point.Y-frame.Top,scale)||info.Bounds.Bottom<=info.Bounds.Top||frame.Right-frame.Left<260*scale)return null;
    bounds=new ShellBridge.Rect(frame.Left+1,Math.Max(frame.Top,info.Bounds.Top),frame.Right-1,Math.Min(point.Y,info.Bounds.Bottom));
    if(bounds.Bottom-bounds.Top<18*scale||bounds.Bottom-bounds.Top>48*scale)return null;
   }
   var title=new StringBuilder(512);GetWindowText(hwnd,title,title.Capacity);
   return new CaptionTarget{Handle=hwnd,Bounds=bounds,Title=title.ToString(),Process=process,ControlsOnly=compact,CanMinimize=(style&0x20000)!=0,CanMaximize=(style&0x10000)!=0};
  }
  internal static bool Command(IntPtr hwnd,int command){if(!ShellBridge.IsWindow(hwnd))return false;return PostMessage(hwnd,0x112,new IntPtr(command),IntPtr.Zero);}
  internal static void Maximize(IntPtr hwnd){Command(hwnd,IsZoomed(hwnd)?0xf120:0xf030);}
  internal static void BeginDrag(IntPtr hwnd){PixelPoint point;if(!GetCursorPos(out point))return;ReleaseCapture();SetForegroundWindow(hwnd);PostMessage(hwnd,0x00a1,new IntPtr(2),new IntPtr(unchecked((int)((point.X&0xffff)|((point.Y&0xffff)<<16)))));}
  internal static void Place(IntPtr own,CaptionTarget target){if(GetStyle(own,-8)!=target.Handle)SetStyle(own,-8,target.Handle);var previous=GetWindow(target.Handle,3);uint flags=0x10|0x200;if(previous==own)flags|=4;SetWindowPos(own,previous,target.Bounds.Left,target.Bounds.Top,target.Bounds.Right-target.Bounds.Left,target.Bounds.Bottom-target.Bounds.Top,flags);}
  internal static void Detach(IntPtr own){if(own!=IntPtr.Zero&&ShellBridge.IsWindow(own))SetStyle(own,-8,IntPtr.Zero);}
 }

 internal sealed class MacCaptionOverlay:Window {
  internal IntPtr Target;
  internal bool IsClosed;
  string title;
  bool light;
  bool compact;
  CaptionTarget latest;
  ShellBridge.Rect placedBounds;
  double placedScale;
  IntPtr placedTarget;
  Button yellow,blue;
  internal MacCaptionOverlay(){
   Title="Estilo de janelas · BifrostBar";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Focusable=false;Background=Brushes.Transparent;AllowsTransparency=true;Topmost=false;WindowStartupLocation=WindowStartupLocation.Manual;
   SourceInitialized+=(s,e)=>{var source=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);ShellBridge.ConfigureShellSurface(source.Handle);source.AddHook((IntPtr h,int m,IntPtr w,IntPtr l,ref bool handled)=>{if(m==0x21){handled=true;return new IntPtr(3);}if(m==0x2e0)Dispatcher.BeginInvoke(new Action(ApplyBounds),DispatcherPriority.Loaded);return IntPtr.Zero;});};
   Closed+=(s,e)=>IsClosed=true;
  }
  internal void Display(CaptionTarget target,bool useLight){
   latest=target;
   if(Target!=target.Handle||title!=target.Title||light!=useLight||compact!=target.ControlsOnly){Target=target.Handle;title=target.Title;light=useLight;compact=target.ControlsOnly;Action close=()=>{var handle=Target;Dismiss();CaptionNative.Command(handle,0xf060);};Action minimize=()=>{var handle=Target;Dismiss();CaptionNative.Command(handle,0xf020);};Border header;
    if(compact){var buttons=MacCaption.Buttons(close,()=>CaptionNative.Maximize(Target),minimize,out yellow,out blue);var slots=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};foreach(Button button in buttons.Children){button.Width=double.NaN;button.Height=double.NaN;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.VerticalAlignment=VerticalAlignment.Stretch;}while(buttons.Children.Count>0){var button=buttons.Children[0];buttons.Children.RemoveAt(0);slots.Children.Add(button);}header=new Border{Background=CaptionNative.CaptionSurface(Target,light),CornerRadius=new CornerRadius(0,7,0,0),ClipToBounds=true,Child=slots};}
    else header=MacCaption.Header(title,close,()=>CaptionNative.Maximize(Target),minimize,light,out yellow,out blue);
    header.MouseLeftButtonDown+=(s,e)=>{if(e.OriginalSource is Button||FindButton(e.OriginalSource as DependencyObject))return;e.Handled=true;if(e.ClickCount==2)CaptionNative.Maximize(Target);else{var handle=Target;Dismiss();CaptionNative.BeginDrag(handle);}};Content=header;
   }
   if(compact)((Border)Content).Background=CaptionNative.CaptionSurface(Target,light);yellow.IsEnabled=target.CanMaximize;blue.IsEnabled=target.CanMinimize;
   var own=new WindowInteropHelper(this).EnsureHandle();if(!IsVisible)Show();ApplyBounds();
  }
  void ApplyBounds(){if(latest==null||IsClosed||!IsVisible)return;var source=PresentationSource.FromVisual(this);double scale=source==null?1:source.CompositionTarget.TransformToDevice.M11;var bounds=latest.Bounds;ShellBridge.Rect actual;bool exact=ShellBridge.GetWindowRect(new WindowInteropHelper(this).Handle,out actual)&&actual.Left==bounds.Left&&actual.Top==bounds.Top&&actual.Right==bounds.Right&&actual.Bottom==bounds.Bottom;if(exact&&placedTarget==latest.Handle&&placedScale==scale&&placedBounds.Left==bounds.Left&&placedBounds.Top==bounds.Top&&placedBounds.Right==bounds.Right&&placedBounds.Bottom==bounds.Bottom)return;Width=(bounds.Right-bounds.Left)/scale;Height=(bounds.Bottom-bounds.Top)/scale;CaptionNative.Place(new WindowInteropHelper(this).Handle,latest);placedTarget=latest.Handle;placedBounds=bounds;placedScale=scale;}
  static bool FindButton(DependencyObject item){while(item!=null){if(item is Button)return true;item=VisualTreeHelper.GetParent(item);}return false;}
  internal void Dismiss(){latest=null;placedTarget=IntPtr.Zero;try{if(IsVisible&&!IsClosed)Hide();CaptionNative.Detach(new WindowInteropHelper(this).Handle);}catch(InvalidOperationException){IsClosed=true;}Target=IntPtr.Zero;}
 }

 internal static class WindowAppearance {
  static DispatcherTimer timer;
  static Preferences preferences;
  static readonly Dictionary<IntPtr,MacCaptionOverlay> overlays=new Dictionary<IntPtr,MacCaptionOverlay>();
  static readonly List<IntPtr> hooks=new List<IntPtr>();
  delegate void WindowEvent(IntPtr hook,uint code,IntPtr hwnd,int objectId,int childId,uint thread,uint time);
  static WindowEvent eventCallback;
  [DllImport("user32.dll")]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,WindowEvent callback,uint process,uint thread,uint flags);
  [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
  static System.Windows.Forms.Form demonstration;
  static bool suspended,updating,refreshQueued;
  internal static string Status="Desativado";
  internal static bool Visible{get{return overlays.Values.Any(view=>!view.IsClosed&&view.IsVisible);}}
  internal static int StyledCount{get{return overlays.Values.Count(view=>!view.IsClosed&&view.IsVisible);}}
  internal static void Configure(Preferences value){
   preferences=value;if(!value.MacWindowStyle){Stop();return;}suspended=false;
   if(timer==null){timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(200)};timer.Tick+=(s,e)=>Update();timer.Start();
    eventCallback=(hook,code,hwnd,obj,child,thread,time)=>{
     if(hwnd==IntPtr.Zero||obj!=0||child!=0||suspended)return;
     if(code==0x800b&&overlays.ContainsKey(hwnd)&&!updating){Refresh(hwnd);return;}
     if(!refreshQueued){refreshQueued=true;timer.Dispatcher.BeginInvoke(new Action(()=>{refreshQueued=false;if(timer!=null)Update();}),DispatcherPriority.Render);}
    };
    foreach(var range in new[]{new uint[]{3,3},new uint[]{0xa,0xb},new uint[]{0x16,0x17},new uint[]{0x8000,0x8003},new uint[]{0x800b,0x800b}}){var hook=SetWinEventHook(range[0],range[1],IntPtr.Zero,eventCallback,0,0,2);if(hook!=IntPtr.Zero)hooks.Add(hook);}
   }
   Update();
  }
  static CaptionTarget Target(IntPtr handle){return CaptionNative.Inspect(handle,demonstration!=null&&!demonstration.IsDisposed&&handle==demonstration.Handle);}
  static void Refresh(IntPtr handle){
   if(preferences==null||!preferences.MacWindowStyle||suspended)return;
   try{
    var target=Target(handle);
    if(target==null||(preferences.WindowStyleExcluded!=null&&preferences.WindowStyleExcluded.Contains(target.Process))||SystemParameters.HighContrast){Remove(handle);return;}
    MacCaptionOverlay view;if(!overlays.TryGetValue(handle,out view)||view.IsClosed){view=new MacCaptionOverlay();overlays[handle]=view;}
    view.Display(target,preferences.MacWindowLight);
   }catch{Remove(handle);}
  }
  static void Remove(IntPtr handle){MacCaptionOverlay view;if(!overlays.TryGetValue(handle,out view))return;overlays.Remove(handle);if(!view.IsClosed){view.Dismiss();if(!view.IsClosed)view.Close();}}
  static void Update(){
   if(updating)return;if(preferences==null||!preferences.MacWindowStyle||suspended){Dismiss();return;}updating=true;
   try{
    var handles=new HashSet<IntPtr>(WindowTracker.Current().Select(window=>window.Handle));if(demonstration!=null&&!demonstration.IsDisposed)handles.Add(demonstration.Handle);
    foreach(var handle in overlays.Keys.Where(handle=>!handles.Contains(handle)).ToArray())Remove(handle);
    foreach(var handle in handles)Refresh(handle);
    var foreground=ShellBridge.GetForegroundWindow();
    bool ownFrame=Application.Current!=null&&Application.Current.Windows.OfType<Window>().Any(window=>new WindowInteropHelper(window).Handle==foreground&&WindowChrome.GetWindowChrome(window)!=null);
    Status=StyledCount>0?"Aplicado em "+StyledCount+(StyledCount==1?" janela compatível":" janelas compatíveis"):ownFrame?"Aplicado às configurações do BifrostBar":"Aguardando janelas compatíveis";
   }finally{updating=false;}
  }
  static void Dismiss(){foreach(var view in overlays.Values.ToArray())if(!view.IsClosed)view.Dismiss();}
  internal static void Pause(){suspended=true;Dismiss();Status="Pausado";}
  internal static void Stop(){if(timer!=null){timer.Stop();timer=null;}foreach(var hook in hooks)UnhookWinEvent(hook);hooks.Clear();eventCallback=null;foreach(var handle in overlays.Keys.ToArray())Remove(handle);Status="Desativado";}
  internal static string ActiveProcess(){var target=Target(ShellBridge.GetForegroundWindow());return target==null?null:target.Process;}
  internal static void Demonstrate(){
   if(demonstration!=null&&!demonstration.IsDisposed){if(demonstration.WindowState==System.Windows.Forms.FormWindowState.Minimized)demonstration.WindowState=System.Windows.Forms.FormWindowState.Normal;demonstration.Show();demonstration.Activate();return;}
   demonstration=new System.Windows.Forms.Form{Text="Janela compatível · BifrostBar",Width=640,Height=400,StartPosition=System.Windows.Forms.FormStartPosition.CenterScreen,BackColor=System.Drawing.Color.FromArgb(28,35,44),ForeColor=System.Drawing.Color.White};
   demonstration.Controls.Add(new System.Windows.Forms.Label{Text="Seu Windows, do seu jeito.\n\nEsta janela usa a barra de título padrão do Windows.\nExperimente os botões de fechar, maximizar e minimizar.\n\nDesative o estilo em Configurações → Janelas\npara comparar com os controles originais.",AutoSize=false,Dock=System.Windows.Forms.DockStyle.Fill,Padding=new System.Windows.Forms.Padding(36),Font=new System.Drawing.Font("Segoe UI",12)});
   demonstration.FormClosed+=(s,e)=>demonstration=null;demonstration.Show();demonstration.Activate();
  }
  internal static void Check(string path){
   var results=new List<string>();
   if(!CaptionNative.StandardFrame(0xcf0000,0,30,1)||!CaptionNative.StandardFrame(0xcf0000,0,38,1.25)||CaptionNative.StandardFrame(0xcf0000,0,8,1)||CaptionNative.StandardFrame(0xcf0000,0x80,30,1)||CaptionNative.StandardFrame(0xcf0000|0x40000000,0,30,1))throw new Exception("Filtro de barras nativas incorreto.");results.Add("Barras nativas, cliente personalizado, tool windows, filhos e DPI filtrados");if(!CaptionNative.CustomFrameApp("explorer","CabinetWClass")||CaptionNative.CustomFrameApp("brave","Chrome_WidgetWin_1")||CaptionNative.CustomFrameApp("discord","Chrome_WidgetWin_1")||CaptionNative.CustomFrameApp("explorer","Progman"))throw new Exception("Adaptadores de aplicativos incorretos.");results.Add("Explorador delimitado por processo/classe; navegadores excluídos para preservar suas interfaces");
   using(var form=new System.Windows.Forms.Form{Text="Janela de teste BifrostBar",Width=640,Height=400,ShowInTaskbar=true}){
    form.Show();ShellBridge.ShowWindow(form.Handle,5);Pump();var handle=form.Handle;var target=CaptionNative.Inspect(handle,true);if(target==null)throw new Exception("Janela padrão não reconhecida: "+CaptionNative.GeometryCheck(handle));results.Add("Janela padrão real reconhecida");
    var before=NativeStyle(handle);var view=new MacCaptionOverlay();try{
     foreach(var screen in System.Windows.Forms.Screen.AllScreens){form.SetBounds(screen.WorkingArea.Left+80,screen.WorkingArea.Top+80,640,400);Pump();target=CaptionNative.Inspect(handle,true);if(target==null)throw new Exception("Janela não reconhecida após mudar de monitor.");view.Display(target,false);view.UpdateLayout();Pump();ShellBridge.Rect actual;if(!ShellBridge.GetWindowRect(new WindowInteropHelper(view).Handle,out actual)||Math.Abs(actual.Left-target.Bounds.Left)>1||Math.Abs(actual.Top-target.Bounds.Top)>1||Math.Abs(actual.Right-target.Bounds.Right)>1||Math.Abs(actual.Bottom-target.Bounds.Bottom)>1)throw new Exception("Posicionamento incorreto entre monitores. Esperado="+target.Bounds.Left+","+target.Bounds.Top+","+target.Bounds.Right+","+target.Bounds.Bottom+"; atual="+actual.Left+","+actual.Top+","+actual.Right+","+actual.Bottom);view.Dismiss();}
     target=CaptionNative.Inspect(handle,true);view.Display(target,false);Pump();var shifted=new ShellBridge.Rect(target.Bounds.Left+20,target.Bounds.Top+10,target.Bounds.Right+20,target.Bounds.Bottom+10);ShellBridge.PlaceSurface(new WindowInteropHelper(view).Handle,shifted);view.Display(target,false);Pump();ShellBridge.Rect repaired;ShellBridge.GetWindowRect(new WindowInteropHelper(view).Handle,out repaired);if(repaired.Left!=target.Bounds.Left||repaired.Top!=target.Bounds.Top||repaired.Right!=target.Bounds.Right||repaired.Bottom!=target.Bounds.Bottom)throw new Exception("Deslocamento externo da barra não foi corrigido.");view.Dismiss();results.Add("Deslocamento da superfície corrigido mesmo sem mudança do retângulo de destino");
     if(NativeStyle(handle)!=before)throw new Exception("Estilo da janela de destino alterado.");results.Add("Sobreposição removível e geometria física conferidas em "+System.Windows.Forms.Screen.AllScreens.Length+" monitores sem alterar o estilo nativo");
    }finally{view.Close();}
    CaptionNative.Command(handle,0xf020);Pump();if(form.WindowState!=System.Windows.Forms.FormWindowState.Minimized)throw new Exception("Minimizar falhou.");CaptionNative.Command(handle,0xf120);Pump();CaptionNative.Maximize(handle);Pump();if(form.WindowState!=System.Windows.Forms.FormWindowState.Maximized)throw new Exception("Maximizar falhou.");CaptionNative.Maximize(handle);Pump();if(form.WindowState!=System.Windows.Forms.FormWindowState.Normal)throw new Exception("Restaurar falhou.");results.Add("Comandos reais de minimizar, maximizar e restaurar verificados");
    bool asked=false;form.FormClosing+=(s,e)=>{asked=true;e.Cancel=true;};CaptionNative.Command(handle,0xf060);Pump();if(!asked||!ShellBridge.IsWindow(handle))throw new Exception("Fechamento cancelável incorreto.");results.Add("Fechar respeita a confirmação do aplicativo");
   }
   Button yellow,blue;var row=MacCaption.Buttons(()=>{},()=>{},()=>{},out yellow,out blue);if(row.Children.Count!=3||AutomationProperties.GetName((Button)row.Children[0])!="Minimizar janela"||AutomationProperties.GetName((Button)row.Children[2])!="Fechar janela"||AutomationProperties.GetName(yellow)!="Maximizar ou restaurar"||AutomationProperties.GetName(blue)!="Minimizar janela")throw new Exception("Botões sem ordem ou acessibilidade.");results.Add("Ordem azul/amarelo/vermelho e rótulos acessíveis verificados");
   var own=new Window{Title="Configurações de teste",Content=new Border()};try{var style=own.WindowStyle;MacOwnFrame.Apply(own,true);if(WindowChrome.GetWindowChrome(own)==null||own.WindowStyle!=WindowStyle.None)throw new Exception("Frame próprio não aplicado.");MacOwnFrame.Apply(own,false);if(WindowChrome.GetWindowChrome(own)!=null||own.WindowStyle!=style)throw new Exception("Frame próprio não restaurado.");results.Add("WindowChrome das configurações aplicado e restaurado");}finally{own.Close();}
   using(var first=new System.Windows.Forms.Form{Text="Primeira janela",Width=500,Height=300})using(var second=new System.Windows.Forms.Form{Text="Segunda janela",Width=500,Height=300}){first.Show();second.Show();ShellBridge.ShowWindow(first.Handle,5);ShellBridge.ShowWindow(second.Handle,5);Pump();var a=CaptionNative.Inspect(first.Handle,true);var b=CaptionNative.Inspect(second.Handle,true);if(a==null||b==null)throw new Exception("Janelas de foco não reconhecidas.");var left=new MacCaptionOverlay();var right=new MacCaptionOverlay();try{left.Display(a,false);right.Display(b,false);second.Activate();Pump();if(!left.IsVisible||!right.IsVisible)throw new Exception("Barra desapareceu ao trocar o foco.");results.Add("Duas barras de título mantidas ao trocar o foco entre janelas");}finally{left.Dismiss();right.Dismiss();if(!left.IsClosed)left.Close();if(!right.IsClosed)right.Close();}}
   var prefs=new Preferences{MacWindowStyle=true,MacWindowLight=true,WindowStyleExcluded=new List<string>{"teste"}};var json=new System.Web.Script.Serialization.JavaScriptSerializer();var restored=json.Deserialize<Preferences>(json.Serialize(prefs));if(!restored.MacWindowStyle||!restored.MacWindowLight||restored.WindowStyleExcluded.Count!=1)throw new Exception("Preferências do módulo não preservadas.");results.Add("Ativação, tema e exclusões preservados na configuração");
   using(var closing=new System.Windows.Forms.Form{Text="Fechamento de teste",Width=500,Height=300}){closing.Show();ShellBridge.ShowWindow(closing.Handle,5);Pump();var target=CaptionNative.Inspect(closing.Handle,true);if(target==null)throw new Exception("Janela de encerramento não reconhecida.");var auxiliary=new MacCaptionOverlay();auxiliary.Display(target,false);closing.Close();Pump();auxiliary.Dismiss();if(!auxiliary.IsClosed)auxiliary.Close();results.Add("Encerramento da janela de destino não deixa uma barra órfã");}
   File.WriteAllText(path,string.Join(Environment.NewLine,results));
  }
  [DllImport("user32.dll",EntryPoint="GetWindowLongPtrW")]static extern IntPtr NativeStyleValue(IntPtr hwnd,int index);
  static long NativeStyle(IntPtr hwnd){return NativeStyleValue(hwnd,-16).ToInt64();}
  static void Pump(){for(int i=0;i<12;i++){System.Windows.Forms.Application.DoEvents();System.Threading.Thread.Sleep(10);}}
 }
 public partial class Dock {
  void RenderWindowStyleSettings(){
   var panel=SettingsPage("Janelas","Um visual mais leve para as suas janelas. Personalize as janelas compatíveis visíveis, incluindo controles compatíveis do Explorador.");
   panel.Children.Add(SettingsRow("Estilo de Mac","Controles à direita: azul minimiza, amarelo maximiza/restaura e vermelho fecha.",SettingsSwitch(prefs.MacWindowStyle,value=>{prefs.MacWindowStyle=value;RenderWindowStyleSettings();}),"\uE737"));
   var preview=new StackPanel();Button yellow,blue;
   var header=MacCaption.Header("Prévia do estilo",()=>{},()=>{},()=>{},prefs.MacWindowLight,out yellow,out blue);header.Height=38;
   var example=new Border{CornerRadius=new CornerRadius(10),BorderBrush=SettingsBrush("#415164"),BorderThickness=new Thickness(1),Child=header,ClipToBounds=true};preview.Children.Add(example);
   var legend=SettingsText("Azul minimiza · Amarelo maximiza/restaura · Vermelho fecha",11);legend.Margin=new Thickness(0,10,0,0);preview.Children.Add(legend);panel.Children.Add(SettingsCard(preview));
   panel.Children.Add(SettingsRow("Superfície clara","Use um acabamento claro nas barras de título dos outros aplicativos.",SettingsSwitch(prefs.MacWindowLight,value=>{prefs.MacWindowLight=value;RenderWindowStyleSettings();}),"\uE793"));
   windowStyleStatus=SettingsText(previewMode?"Prévia do estilo de janelas":WindowAppearance.Status,12,"#91D4EC");panel.Children.Add(SettingsCard(windowStyleStatus));
   var demonstrate=SettingsButton("Abrir janela de teste",WindowAppearance.Demonstrate);demonstrate.IsEnabled=prefs.MacWindowStyle&&!previewMode;panel.Children.Add(SettingsRow("Experimente o estilo","Uma janela de demonstração para testar os controles.",demonstrate,"\uE7C3"));
   panel.Children.Add(SettingsText("Compatibilidade",16,"#F2F5FA"));
   panel.Children.Add(SettingsText("O Explorador pode usar uma barra auxiliar sobre os controles da janela. Navegadores ficam com a interface original: este módulo não substitui os controles internos deles. Jogos em tela cheia, caixas de diálogo e telas protegidas também ficam fora da personalização. Desativar o módulo ou sair do BifrostBar remove a personalização imediatamente.",12));
   var exclusions=new StackPanel{Margin=new Thickness(0,18,0,0)};
   exclusions.Children.Add(SettingsText("Desativar por aplicativo",13,"#F2F5FA"));
   var apps=previewMode?new List<OpenWindow>():WindowTracker.Current().Where(w=>!string.IsNullOrEmpty(w.Key)).GroupBy(w=>w.Key).Select(g=>g.First()).OrderBy(w=>w.Key).ToList();
   var picker=new ComboBox{MinWidth=180,MaxWidth=240,ItemsSource=apps.Select(w=>ShellBridge.FriendlyName(ShellBridge.ExecutableName(w.Path),w.Key)).ToArray(),SelectedIndex=apps.Count>0?0:-1};
   var exclude=SettingsButton("Desativar neste app",()=>{if(picker.SelectedIndex<0)return;if(prefs.WindowStyleExcluded==null)prefs.WindowStyleExcluded=new List<string>();var key=apps[picker.SelectedIndex].Key;if(!prefs.WindowStyleExcluded.Contains(key))prefs.WindowStyleExcluded.Add(key);Save();RenderWindowStyleSettings();});exclude.IsEnabled=apps.Count>0;
   var controls=new StackPanel{Orientation=Orientation.Horizontal};controls.Children.Add(picker);exclude.Margin=new Thickness(8,0,0,0);controls.Children.Add(exclude);exclusions.Children.Add(controls);
   foreach(var key in (prefs.WindowStyleExcluded??new List<string>()).ToArray()){string selected=key;var row=new DockPanel{Margin=new Thickness(0,9,0,0)};var restore=SettingsButton("Permitir",()=>{prefs.WindowStyleExcluded.Remove(selected);Save();RenderWindowStyleSettings();});System.Windows.Controls.DockPanel.SetDock(restore,System.Windows.Controls.Dock.Right);row.Children.Add(restore);row.Children.Add(SettingsText(ShellBridge.FriendlyName(key,key)));exclusions.Children.Add(row);}
   panel.Children.Add(SettingsCard(exclusions));
  }
 }
}
