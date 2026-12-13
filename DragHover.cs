using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace FluentDock {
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
   try{return !data.GetDataPresent("FluentDock.PinnedApplication",false)&&!data.GetDataPresent("FluentDock.TrayIcon",false);}catch{return false;}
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
   var files=new DataObject(DataFormats.FileDrop,new[]{Path.Combine(Path.GetTempPath(),"FluentDock-drag-test.txt")});
   var pin=new DataObject();pin.SetData("FluentDock.PinnedApplication",new Shortcut{Name="Teste"});
   if(!IsExternal(files)||!IsExternal(new DataObject(DataFormats.UnicodeText,"Teste"))||IsExternal(pin)||IsExternal(null))throw new InvalidOperationException("Arraste externo confundido com reorganização de ícones.");
   File.WriteAllText(path,"Arraste: espera, ativação única, saída/cancelamento, reentrada, troca de destino e separação dos fixados verificados. Nenhum arquivo foi aberto ou movido.");
  }
  static void Pump(int milliseconds){var frame=new DispatcherFrame();var end=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(milliseconds)};end.Tick+=(s,e)=>{end.Stop();frame.Continue=false;};end.Start();Dispatcher.PushFrame(frame);}
 }
 public partial class Dock {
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
    if(inside){dragAnchor=button;if(previewDelay!=null)previewDelay.Stop();if(previewDismiss!=null)previewDismiss.Stop();}
    else if(dragAnchor==button){dragAnchor=null;if(dragPreviews)SchedulePreviewDismiss();}
   });
  }
 }
}
