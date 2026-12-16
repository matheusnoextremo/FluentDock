using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BifrostBar {
 public partial class Dock {
  const string TrayDragFormat="BifrostBar.TrayIcon";
  StackPanel trayStrip;
  Button trayOverflow;
  bool trayGridOpen;
  static bool draggingTrayIcons;
  static Dock pendingTrayRefresh;
  static string TrayKey(Shortcut app){
   var icon=TrayBridge.Find(app.NativeIconId);
   if(!string.IsNullOrEmpty(app.NativeIconId)&&app.NativeIconId.StartsWith("g:"))return app.NativeIconId;
   return (app.Target??app.Key??app.Name??"").ToLowerInvariant()+"|"+(icon==null?"0":icon.Uid.ToString());
  }
  static void EnsureTrayLayout(Preferences preferences,List<Shortcut> apps){
   if(preferences.TrayOrder==null){preferences.TrayOrder=new List<string>();preferences.HiddenTrayIcons=new List<string>();foreach(var app in apps){string key=TrayKey(app);if(!preferences.TrayOrder.Contains(key)){if(preferences.TrayOrder.Count>=4)preferences.HiddenTrayIcons.Add(key);preferences.TrayOrder.Add(key);}}}
   if(preferences.HiddenTrayIcons==null)preferences.HiddenTrayIcons=new List<string>();
   foreach(var app in apps){string key=TrayKey(app);if(!preferences.TrayOrder.Contains(key)){string fallback=(app.Target??app.Key??app.Name??"").ToLowerInvariant()+"|0";int index=preferences.TrayOrder.IndexOf(fallback);if(index>=0){preferences.TrayOrder[index]=key;int hidden=preferences.HiddenTrayIcons.IndexOf(fallback);if(hidden>=0)preferences.HiddenTrayIcons[hidden]=key;}else{preferences.TrayOrder.Add(key);preferences.HiddenTrayIcons.Add(key);}}}
  }
  static List<Shortcut> TrayItems(Preferences preferences,List<Shortcut> apps,bool hidden){if(preferences.TrayOrder==null&&apps.All(a=>string.IsNullOrEmpty(a.NativeIconId)))return hidden?apps.Skip(4).ToList():apps.Take(4).ToList();EnsureTrayLayout(preferences,apps);return apps.Where(a=>preferences.HiddenTrayIcons.Contains(TrayKey(a))==hidden).OrderBy(a=>preferences.TrayOrder.IndexOf(TrayKey(a))).ToList();}
  static void PlaceTrayIcon(Preferences preferences,List<Shortcut> apps,Shortcut app,bool hidden,Shortcut target,bool after){
   EnsureTrayLayout(preferences,apps);string key=TrayKey(app),next=target==null?null:TrayKey(target);if(key==next)return;
   preferences.TrayOrder.Remove(key);int index=next==null?-1:preferences.TrayOrder.IndexOf(next);preferences.TrayOrder.Insert(index<0?preferences.TrayOrder.Count:index+(after?1:0),key);
   preferences.HiddenTrayIcons.RemoveAll(k=>k==key);if(hidden)preferences.HiddenTrayIcons.Add(key);
  }
  void AttachTrayDrop(FrameworkElement target,bool hidden,Shortcut relative=null){
   target.AllowDrop=true;
   target.DragOver+=(s,e)=>{if(!e.Data.GetDataPresent(TrayDragFormat))return;target.Opacity=.72;e.Effects=DragDropEffects.Move;e.Handled=true;};
   target.DragLeave+=(s,e)=>target.Opacity=1;
   target.Drop+=(s,e)=>{if(!e.Data.GetDataPresent(TrayDragFormat))return;target.Opacity=1;var app=e.Data.GetData(TrayDragFormat) as Shortcut;if(app==null)return;PlaceTrayIcon(prefs,BackgroundApps.Current(),app,hidden,relative,relative!=null&&e.GetPosition(target).X>target.ActualWidth/2);e.Effects=DragDropEffects.Move;e.Handled=true;if(draggingTrayIcons)pendingTrayRefresh=this;else Dispatcher.BeginInvoke(new Action(RefreshTrayLayout));};
  }
  void AttachTrayDrag(Button button,Shortcut app,bool hidden){
   Point origin=new Point();bool pressed=false;
   button.PreviewMouseLeftButtonDown+=(s,e)=>{origin=e.GetPosition(button);pressed=true;};
   button.PreviewMouseLeftButtonUp+=(s,e)=>pressed=false;
   button.PreviewMouseMove+=(s,e)=>{
    if(!pressed||draggingApp||e.LeftButton!=MouseButtonState.Pressed)return;var point=e.GetPosition(button);
    if(Math.Abs(point.X-origin.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(point.Y-origin.Y)<SystemParameters.MinimumVerticalDragDistance)return;
    pressed=false;draggingApp=true;draggingTrayIcons=true;button.ReleaseMouseCapture();ResetMagnification();e.Handled=true;
    var panel=trayGridOpen?systemPanel:null;if(panel!=null)panel.StaysOpen=true;
    try{var data=new DataObject();data.SetData(TrayDragFormat,app);DragDrop.DoDragDrop(button,data,DragDropEffects.Move);}
    finally{draggingApp=false;draggingTrayIcons=false;button.ReleaseMouseCapture();if(panel!=null)panel.StaysOpen=false;if(trayGridOpen&&systemPanel!=null)systemPanel.StaysOpen=false;if(pendingTrayRefresh!=null){var refresh=pendingTrayRefresh;pendingTrayRefresh=null;Dispatcher.BeginInvoke(new Action(refresh.RefreshTrayLayout));}}
   };
   AttachTrayDrop(button,hidden,app);
  }
  void RefreshTrayLayout(){
   Save();foreach(var bar in displays.Concat(new[]{this}).Distinct().Where(b=>!b.quitting)){
    if(bar.trayStrip!=null)bar.PopulateTrayStrip();
    if(bar.trayGridOpen&&bar.systemPanel!=null&&bar.systemPanel.IsOpen)bar.systemPanel.Child=bar.BuildTrayGrid(TrayItems(prefs,BackgroundApps.Current(),true),app=>{bar.CloseSystemPanel();bar.OpenBackground(app,bar.trayOverflow);});
   }
  }
  void PopulateTrayStrip(){
   trayStrip.Children.Clear();var apps=BackgroundApps.Current();
   foreach(var app in TrayItems(prefs,apps,false)){
    var selected=app;var source=BackgroundIcon(app);Button button=null;
    button=MakeButton(source!=null?(object)new Image{Source=source,Width=18,Height=18,Stretch=System.Windows.Media.Stretch.Uniform}:Glyph("\uE8A5",16),app.Name,()=>OpenBackground(selected,button));button.Width=25;button.Height=30;AttachNativeContext(button,selected);AttachTrayDrag(button,selected,false);trayStrip.Children.Add(button);
   }
   Button extra=trayOverflow;if(extra==null){extra=MakeButton(Glyph("\uE70E",12),"Ícones ocultos · arraste para mostrar ou esconder",()=>ToggleTrayGrid(extra));extra.Width=23;extra.Height=30;
    AttachTrayDrop(extra,true);extra.DragEnter+=(s,e)=>{if(e.Data.GetDataPresent(TrayDragFormat)&&!trayGridOpen)ToggleTrayGrid(extra);};trayOverflow=extra;
   }else{var parent=extra.Parent as Panel;if(parent!=null)parent.Children.Remove(extra);}trayStrip.Children.Add(extra);
  }
  static void CheckTrayLayout(){
   var samples=Enumerable.Range(0,8).Select(i=>new Shortcut{Target="app"+i,Name="Aplicativo "+i}).ToList();var preferences=new Preferences();EnsureTrayLayout(preferences,samples);
   if(TrayItems(preferences,samples,false).Count!=4||TrayItems(preferences,samples,true).Count!=4)throw new InvalidOperationException("Separação inicial incorreta.");
   PlaceTrayIcon(preferences,samples,samples[5],false,samples[1],false);
   if(string.Join(",",TrayItems(preferences,samples,false).Select(a=>a.Target))!="app0,app5,app1,app2,app3")throw new InvalidOperationException("Mover do painel para a barra falhou.");
   PlaceTrayIcon(preferences,samples,samples[0],true,samples[4],true);
   PlaceTrayIcon(preferences,samples,samples[3],false,samples[5],false);
   if(string.Join(",",TrayItems(preferences,samples,false).Select(a=>a.Target))!="app3,app5,app1,app2"||string.Join(",",TrayItems(preferences,samples,true).Select(a=>a.Target))!="app4,app0,app6,app7")throw new InvalidOperationException("Ocultar ou reordenar falhou.");
   var restored=Json.Deserialize<Preferences>(Json.Serialize(preferences));
   if(string.Join(",",TrayItems(restored,samples,false).Select(TrayKey))!=string.Join(",",TrayItems(preferences,samples,false).Select(TrayKey)))throw new InvalidOperationException("Ordem não preservada após recarregar.");
   samples.Add(new Shortcut{Target="novo"});if(!TrayItems(restored,samples,true).Any(a=>a.Target=="novo"))throw new InvalidOperationException("Novo ícone não foi para os ocultos.");
   if(TrayItems(restored,samples,false).Intersect(TrayItems(restored,samples,true)).Any())throw new InvalidOperationException("Ícones duplicados entre barra e painel.");
   System.IO.File.WriteAllText(System.IO.Path.Combine(Home,"tray-layout-check.txt"),"Mover entre barra e painel, reordenar nos dois sentidos, ocultar, evitar duplicação e preservar preferências após recarregar: OK.");
  }
 }
}
