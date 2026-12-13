using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace FluentDock {
 public partial class Dock {
  [DllImport("user32.dll")]static extern short GetKeyState(int key);
  delegate IntPtr LockHookProcedure(int code,IntPtr message,IntPtr data);
  [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWindowsHookEx(int kind,LockHookProcedure callback,IntPtr module,uint thread);
  [DllImport("user32.dll")]static extern bool UnhookWindowsHookEx(IntPtr hook);
  [DllImport("user32.dll")]static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandle(string name);
  static IntPtr lockHook;
  static LockHookProcedure lockHookProcedure;
  static bool lockKeysInitialized;
  static readonly bool[] lockKeyState=new bool[3];
  static readonly int[] lockKeyCodes={0x14,0x90,0x91};
  static readonly string[] lockKeyNames={"Caps Lock","Num Lock","Scroll Lock"};
  Window lockNotice;
  DispatcherTimer lockNoticeTimer;
  // Only lock-key releases are interpreted. Other key events are passed through
  // immediately; no typed characters are collected, logged, or retained.
  static void StartLockKeyWatcher(){if(lockHook!=IntPtr.Zero)return;for(int i=0;i<3;i++)lockKeyState[i]=(GetKeyState(lockKeyCodes[i])&1)!=0;lockKeysInitialized=true;lockHookProcedure=(code,message,data)=>{if(code>=0&&(message.ToInt32()==0x101||message.ToInt32()==0x105)){int key=Marshal.ReadInt32(data);int index=Array.IndexOf(lockKeyCodes,key);if(index>=0){bool active=(GetKeyState(key)&1)!=0;Application.Current.Dispatcher.BeginInvoke(new Action(()=>UpdateLockState(index,active)));}}return CallNextHookEx(lockHook,code,message,data);};lockHook=SetWindowsHookEx(13,lockHookProcedure,GetModuleHandle(null),0);if(lockHook==IntPtr.Zero)Log("Avisos de teclas: registro indisponível, usando leitura periódica.");}
  static void StopLockKeyWatcher(){if(lockHook!=IntPtr.Zero){UnhookWindowsHookEx(lockHook);lockHook=IntPtr.Zero;}lockHookProcedure=null;lockKeysInitialized=false;}
  static void UpdateLockState(int index,bool active){if(lockKeysInitialized&&active!=lockKeyState[index]){var cursor=System.Windows.Forms.Cursor.Position;var target=displays.FirstOrDefault(d=>!d.quitting&&!d.paused&&d.SelectedScreen().Bounds.Contains(cursor))??displays.FirstOrDefault(d=>!d.quitting&&!d.paused);if(target!=null){bool enabled=index==0?target.prefs.LockKeyAlerts:index==1?target.prefs.NumLockAlerts:target.prefs.ScrollLockAlerts;if(enabled)target.ShowLockNotice(lockKeyNames[index],active);}}lockKeyState[index]=active;}
  void CheckLockKeys(){if(lockHook!=IntPtr.Zero)return;for(int i=0;i<3;i++)UpdateLockState(i,(GetKeyState(lockKeyCodes[i])&1)!=0);lockKeysInitialized=true;}
  Window BuildLockNotice(string key,bool enabled){var accent=Color.FromRgb(110,205,234);var window=new Window{Title="Aviso de tecla • FluentDock",Width=250,Height=74,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,ShowActivated=false,Topmost=true,WindowStartupLocation=WindowStartupLocation.Manual};var grid=new Grid{Margin=new Thickness(6)};window.Content=grid;var face=new Border{CornerRadius=new CornerRadius(13),Background=new LinearGradientBrush(Color.FromArgb(246,41,50,64),Color.FromArgb(246,28,35,46),90),BorderBrush=new SolidColorBrush(Color.FromArgb(85,180,202,225)),BorderThickness=new Thickness(1),Padding=new Thickness(17,11,17,10)};grid.Children.Add(face);var content=new Grid();face.Child=content;content.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(30)});content.ColumnDefinitions.Add(new ColumnDefinition());var glyph=new TextBlock{Text=enabled?"\uE72E":"\uE785",FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=19,Foreground=new SolidColorBrush(accent),VerticalAlignment=VerticalAlignment.Center};content.Children.Add(glyph);var copy=new TextBlock{Text=key+(enabled?" ativado":" desativado"),FontSize=12,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Left};Grid.SetColumn(copy,1);content.Children.Add(copy);var progress=new Border{Height=3,Width=160,CornerRadius=new CornerRadius(2),Background=new SolidColorBrush(accent),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,3)};grid.Children.Add(progress);window.Loaded+=(s,e)=>progress.BeginAnimation(FrameworkElement.WidthProperty,new DoubleAnimation(160,0,TimeSpan.FromSeconds(prefs.LockNoticeSeconds)));window.SourceInitialized+=(s,e)=>{var hwnd=new WindowInteropHelper(window).Handle;ShellBridge.ConfigureShellSurface(hwnd);ShellBridge.MakeClickThrough(hwnd);};return window;}
  void CloseLockNotice(){if(lockNoticeTimer!=null){lockNoticeTimer.Stop();lockNoticeTimer=null;}if(lockNotice!=null){var previous=lockNotice;lockNotice=null;previous.Close();}}
  void ShowLockNotice(string key,bool enabled){if(previewMode||quitting||paused||!shellIntegrationReady||ShellBridge.FullscreenCover(SelectedBounds())!=IntPtr.Zero)return;foreach(var display in displays)display.CloseLockNotice();var notice=BuildLockNotice(key,enabled);lockNotice=notice;notice.Owner=this;var source=PresentationSource.FromVisual(this);double scale=source==null?1:source.CompositionTarget.TransformToDevice.M11;var bounds=SelectedScreen().Bounds;var point=shell.PointToScreen(new Point(shell.ActualWidth/2,0));int width=(int)Math.Ceiling(notice.Width*scale),height=(int)Math.Ceiling(notice.Height*scale),left=Math.Max(bounds.Left+8,Math.Min(bounds.Right-width-8,(int)(point.X-width/2))),top=Math.Max(bounds.Top+8,(int)(point.Y-height-8*scale));notice.Left=left/scale;notice.Top=top/scale;notice.Opacity=0;notice.Show();ShellBridge.PlaceSurface(new WindowInteropHelper(notice).Handle,new ShellBridge.Rect(left,top,left+width,top+height));notice.Opacity=1;lockNoticeTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(prefs.LockNoticeSeconds)};lockNoticeTimer.Tick+=(s,e)=>CloseLockNotice();lockNoticeTimer.Start();}
 }
}
