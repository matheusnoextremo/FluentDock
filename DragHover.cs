using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace BifrostBar {
 internal static class DragIconFeedback {
  [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
  static System.Windows.Media.ImageSource FindImage(DependencyObject element){var image=element as System.Windows.Controls.Image;if(image!=null)return image.Source;for(int i=0;i<System.Windows.Media.VisualTreeHelper.GetChildrenCount(element);i++){var source=FindImage(System.Windows.Media.VisualTreeHelper.GetChild(element,i));if(source!=null)return source;}return null;}
  internal static System.Windows.Input.Cursor CursorFor(System.Windows.Media.ImageSource source){
   if(source==null)return null;IntPtr handle=IntPtr.Zero;
   try{var visual=new System.Windows.Media.DrawingVisual();using(var dc=visual.RenderOpen())dc.DrawImage(source,new Rect(0,0,32,32));var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap(32,32,96,96,System.Windows.Media.PixelFormats.Pbgra32);bitmap.Render(visual);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using(var png=new MemoryStream()){encoder.Save(png);png.Position=0;using(var image=new System.Drawing.Bitmap(png))using(var canvas=new System.Drawing.Bitmap(40,40)){using(var graphics=System.Drawing.Graphics.FromImage(canvas)){graphics.DrawImage(image,8,8,32,32);var arrow=new[]{new System.Drawing.Point(1,1),new System.Drawing.Point(1,18),new System.Drawing.Point(6,13),new System.Drawing.Point(10,22),new System.Drawing.Point(14,20),new System.Drawing.Point(10,12),new System.Drawing.Point(17,12)};graphics.FillPolygon(System.Drawing.Brushes.White,arrow);graphics.DrawPolygon(System.Drawing.Pens.Black,arrow);}handle=canvas.GetHicon();using(var icon=System.Drawing.Icon.FromHandle(handle))using(var stream=new MemoryStream()){icon.Save(stream);var bytes=stream.ToArray();bytes[2]=2;bytes[10]=1;bytes[11]=0;bytes[12]=1;bytes[13]=0;return new System.Windows.Input.Cursor(new MemoryStream(bytes));}}}}
   finally{if(handle!=IntPtr.Zero)DestroyIcon(handle);}
  }
  internal static void Run(System.Windows.Controls.Button button,DataObject data){
   System.Windows.Input.Cursor cursor=null;try{cursor=CursorFor(FindImage(button));}catch{}
   System.Windows.GiveFeedbackEventHandler feedback=(s,e)=>{if(cursor==null||e.Effects==DragDropEffects.None){e.UseDefaultCursors=true;return;}e.UseDefaultCursors=false;System.Windows.Input.Mouse.SetCursor(cursor);e.Handled=true;};
   var content=button.Content as FrameworkElement;var original=content==null?null:content.RenderTransform;var origin=content==null?new Point():content.RenderTransformOrigin;
   if(content!=null){var scale=new System.Windows.Media.ScaleTransform(.82,.82);content.RenderTransformOrigin=new Point(.5,.5);content.RenderTransform=scale;if(SystemParameters.ClientAreaAnimation){scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleXProperty,new System.Windows.Media.Animation.DoubleAnimation(1,.82,TimeSpan.FromMilliseconds(130)));scale.BeginAnimation(System.Windows.Media.ScaleTransform.ScaleYProperty,new System.Windows.Media.Animation.DoubleAnimation(1,.82,TimeSpan.FromMilliseconds(130)));}}
   double opacity=button.Opacity;button.Opacity=.65;button.GiveFeedback+=feedback;
   try{DragDrop.DoDragDrop(button,data,DragDropEffects.Move);}finally{button.GiveFeedback-=feedback;System.Windows.Input.Mouse.SetCursor(null);button.Opacity=opacity;if(content!=null){content.RenderTransform=original;content.RenderTransformOrigin=origin;}if(cursor!=null)cursor.Dispose();}
  }
 }
 // An activation target only: the destination application handles the eventual drop.
 internal sealed class DragHoverActivation {
  readonly DispatcherTimer timer;
  readonly Action activate;
  bool inside,activated;
  internal DragHoverActivation(Action activate,int milliseconds=650){
   this.activate=activate;
   timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};
   timer.Tick+=(s,e)=>{timer.Stop();if(!inside||activated)return;activated=true;activate();};
  }
  internal static bool IsExternal(IDataObject data){
   if(data==null)return false;
   try{return !data.GetDataPresent("BifrostBar.PinnedApplication",false)&&!data.GetDataPresent("BifrostBar.TrayIcon",false);}catch{return false;}
  }
  internal void Over(){if(inside)return;inside=true;activated=false;timer.Start();}
  internal void Leave(){inside=false;activated=false;timer.Stop();}
  internal static void Attach(FrameworkElement target,Action activate,Action<bool> hovering=null){
   var hover=new DragHoverActivation(()=>{if(target.IsVisible&&target.IsEnabled)activate();});
   target.AllowDrop=true;
   DragEventHandler over=(s,e)=>{if(!IsExternal(e.Data))return;hover.Over();if(hovering!=null)hovering(true);e.Effects=DragDropEffects.None;e.Handled=true;};
   target.DragEnter+=over;target.DragOver+=over;
   target.DragLeave+=(s,e)=>{hover.Leave();if(hovering!=null)hovering(false);};
   target.Drop+=(s,e)=>{if(!IsExternal(e.Data))return;hover.Leave();if(hovering!=null)hovering(false);e.Effects=DragDropEffects.None;e.Handled=true;};
   target.Unloaded+=(s,e)=>{hover.Leave();if(hovering!=null)hovering(false);};
   target.IsVisibleChanged+=(s,e)=>{if(!target.IsVisible){hover.Leave();if(hovering!=null)hovering(false);}};
  }
  internal static void Check(string path){
   using(var cursor=DragIconFeedback.CursorFor(Branding.Image)){if(cursor==null)throw new InvalidOperationException("Imagem de arraste indisponível.");}
   try{Dock.CheckDragVisual();}catch(Exception ex){File.WriteAllText(path,ex.ToString());Environment.ExitCode=1;return;}
   int fired=0;var hover=new DragHoverActivation(()=>fired++,50);
   hover.Over();Pump(20);if(fired!=0)throw new InvalidOperationException("Passagem rápida ativou a janela.");Pump(90);hover.Over();Pump(90);
   if(fired!=1)throw new InvalidOperationException("Ativação repetida durante o mesmo arraste.");
   hover.Leave();hover.Over();hover.Leave();Pump(90);
   if(fired!=1)throw new InvalidOperationException("Arraste cancelado ativou a janela.");
   hover.Over();Pump(90);hover.Leave();
   if(fired!=2)throw new InvalidOperationException("Novo arraste não rearmou a ativação.");
   var first=new DragHoverActivation(()=>fired+=10,50);var second=new DragHoverActivation(()=>fired+=100,50);
   first.Over();first.Leave();second.Over();Pump(90);second.Leave();
   if(fired!=102)throw new InvalidOperationException("Troca de destino ativou a janela anterior.");
   var files=new DataObject(DataFormats.FileDrop,new[]{Path.Combine(Path.GetTempPath(),"BifrostBar-drag-test.txt")});
   var pin=new DataObject();pin.SetData("BifrostBar.PinnedApplication",new Shortcut{Name="Teste"});
   if(!IsExternal(files)||!IsExternal(new DataObject(DataFormats.UnicodeText,"Teste"))||IsExternal(pin)||IsExternal(null))throw new InvalidOperationException("Arraste externo confundido com reorganização de ícones.");
   File.WriteAllText(path,"Arraste: cursor, bloqueio da ampliação, destino reduzido sem elevação, largura estável, espera, ativação única, saída/cancelamento, reentrada, troca de destino e separação dos fixados verificados. Nenhum arquivo foi aberto ou movido.");
  }
  static void Pump(int milliseconds){var frame=new DispatcherFrame();var end=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};end.Tick+=(s,e)=>{end.Stop();frame.Continue=false;};end.Start();Dispatcher.PushFrame(frame);}
 }
 public partial class Dock {
  void RefreshAppIcon(Shortcut item,System.Collections.Generic.List<OpenWindow> running,System.Windows.Controls.Border tile){
   var first=running.Find(w=>ShellBridge.IsWindow(w.Handle));var source=!string.IsNullOrEmpty(item.IconPath)?ShellBridge.FileIcon(item.IconPath):null;
   source=source??ShellIcons.RuntimePackageIcon(item.Target)??ShellIcons.PackageIcon(item.Target);
   if(source==null&&first!=null)source=ShellIcons.ForWindow(first.IconHandle!=IntPtr.Zero?first.IconHandle:first.Handle);
   source=source??ShellBridge.FileIcon(item.Target);if(source==null&&first!=null)source=ShellBridge.WindowIcon(first);if(source==null)return;
   icons[item.IconPath??item.Target]=source;if(iconColors.Count>128)iconColors.Clear();var image=new System.Windows.Controls.Image{Source=source,Width=Math.Max(20,prefs.IconSize),Height=Math.Max(20,prefs.IconSize),Stretch=System.Windows.Media.Stretch.Uniform};var renewed=ColoredIconTile(image);renewed.Child=null;tile.Child=image;var current=tile.Background as System.Windows.Media.LinearGradientBrush;var next=renewed.Background as System.Windows.Media.LinearGradientBrush;if(current!=null&&next!=null){current.GradientStops.Clear();foreach(var stop in next.GradientStops)current.GradientStops.Add(stop.Clone());}else tile.Background=renewed.Background;tile.BorderBrush=renewed.BorderBrush;
  }
  void AttachIconRefresh(System.Windows.Controls.Button button,Shortcut item,System.Collections.Generic.List<OpenWindow> running,System.Windows.Controls.Border tile){
   DateTime refreshed=DateTime.MinValue;Action refresh=()=>{if((DateTime.UtcNow-refreshed).TotalSeconds<3)return;refreshed=DateTime.UtcNow;RefreshAppIcon(item,running,tile);};button.MouseEnter+=(s,e)=>refresh();button.DragEnter+=(s,e)=>refresh();
  }
  System.Windows.Controls.Button dragAnchor;
  bool dragPreviews;
  void AttachDragActivation(System.Windows.Controls.Button button,System.Collections.Generic.List<OpenWindow> windows){
   if(windows.Count==0)return;
   DragHoverActivation.Attach(button,()=>{
    if(quitting||paused||draggingApp||!IsVisible)return;
    var valid=windows.FindAll(w=>ShellBridge.IsWindow(w.Handle));
    if(valid.Count==1){CloseWindowPreviews();ShellBridge.Activate(valid[0]);}
    else if(valid.Count>1)ShowWindowPreviews(button,valid,true);
   },inside=>{
    if(inside){if(dragAnchor!=button)SetDragTarget(button);dragAnchor=button;if(previewDelay!=null)previewDelay.Stop();if(previewDismiss!=null)previewDismiss.Stop();}
    else if(dragAnchor==button){dragAnchor=null;ResetMagnification();if(dragPreviews)SchedulePreviewDismiss();}
   });
  }
 }
}
