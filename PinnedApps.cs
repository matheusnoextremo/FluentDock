using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BifrostBar {
 public partial class Dock {
  const string PinDragFormat="BifrostBar.PinnedApplication";
  bool draggingApp;
  static int FindPin(List<Shortcut> apps,Shortcut app){string key=app.Key??ShellBridge.AppKey(app.Target);return apps.FindIndex(a=>ReferenceEquals(a,app)||string.Equals(a.Target,app.Target,StringComparison.OrdinalIgnoreCase)||((a.Key??ShellBridge.AppKey(a.Target))==key&&string.Equals(a.MatchTitle,app.MatchTitle,StringComparison.OrdinalIgnoreCase)));}
  static bool ReorderPin(List<Shortcut> apps,int source,int slot){if(source<0||source>=apps.Count)return false;slot=Math.Max(0,Math.Min(apps.Count,slot));if(source<slot)slot--;if(source==slot)return false;var app=apps[source];apps.RemoveAt(source);apps.Insert(slot,app);return true;}
  void RefreshPinnedLayout(){rebuildPending=true;forceWindowRefresh=true;Save();if(!draggingApp)Rebuild();}
  void PinProgram(Shortcut app){if(FindPin(prefs.Apps,app)>=0)return;if(prefs.Apps.Count>=16){MessageBox.Show("Esta versão permite até 16 aplicativos fixados.","BifrostBar");return;}prefs.Apps.Add(new Shortcut{Name=app.Name,Target=app.Target,Key=app.Key,IconPath=app.IconPath,MatchTitle=app.MatchTitle});RefreshPinnedLayout();}
  void MovePin(Shortcut app,int direction){int index=FindPin(prefs.Apps,app);if(index<0)return;if(ReorderPin(prefs.Apps,index,direction<0?index-1:index+2))RefreshPinnedLayout();}
  void AddPinMenu(ContextMenu menu,Shortcut app,bool pinned){if(pinned){menu.Items.Add(new Separator());var left=new MenuItem{Header="Mover para a esquerda",IsEnabled=FindPin(prefs.Apps,app)>0};left.Click+=(s,e)=>MovePin(app,-1);menu.Items.Add(left);var right=new MenuItem{Header="Mover para a direita",IsEnabled=FindPin(prefs.Apps,app)<prefs.Apps.Count-1};right.Click+=(s,e)=>MovePin(app,1);menu.Items.Add(right);}menu.Opened+=(s,e)=>{CloseWindowPreviews();dockMenu=menu;};}
  void AttachPinDrag(Button button,Shortcut app){
   Point origin=new Point();bool pressed=false;
   button.PreviewMouseLeftButtonDown+=(s,e)=>{origin=e.GetPosition(this);pressed=true;};
   button.PreviewMouseLeftButtonUp+=(s,e)=>pressed=false;
   button.PreviewMouseMove+=(s,e)=>{if(!pressed||draggingApp||e.LeftButton!=MouseButtonState.Pressed)return;var point=e.GetPosition(this);if(Math.Abs(point.X-origin.X)<SystemParameters.MinimumHorizontalDragDistance&&Math.Abs(point.Y-origin.Y)<SystemParameters.MinimumVerticalDragDistance)return;pressed=false;CloseWindowPreviews();draggingApp=true;button.ReleaseMouseCapture();ResetMagnification();e.Handled=true;try{var data=new DataObject();data.SetData(PinDragFormat,app);DragIconFeedback.Run(button,data);}finally{draggingApp=false;rebuildPending=true;button.ReleaseMouseCapture();RefreshPinnedLayout();}};
   button.AllowDrop=true;
   button.DragOver+=(s,e)=>{if(!e.Data.GetDataPresent(PinDragFormat))return;button.Opacity=.75;e.Effects=DragDropEffects.Move;e.Handled=true;};
   button.DragLeave+=(s,e)=>button.Opacity=1;
   button.Drop+=(s,e)=>{button.Opacity=1;if(!e.Data.GetDataPresent(PinDragFormat))return;var source=e.Data.GetData(PinDragFormat) as Shortcut;if(source==null)return;int target=FindPin(prefs.Apps,app);int slot=target<0?prefs.Apps.Count:target+(e.GetPosition(button).X>button.ActualWidth/2?1:0);if(FindPin(prefs.Apps,source)<0)PinProgram(source);if(ReorderPin(prefs.Apps,FindPin(prefs.Apps,source),slot))RefreshPinnedLayout();e.Effects=DragDropEffects.Move;e.Handled=true;};
  }
  static void CheckPinReordering(){var apps=new List<Shortcut>{new Shortcut{Name="A"},new Shortcut{Name="B"},new Shortcut{Name="C"}};ReorderPin(apps,0,3);if(string.Join("",apps.Select(a=>a.Name))!="BCA")throw new Exception("Falha ao arrastar para o fim.");ReorderPin(apps,2,0);if(string.Join("",apps.Select(a=>a.Name))!="ABC")throw new Exception("Falha ao arrastar para o início.");if(ReorderPin(apps,1,2)||ReorderPin(apps,-1,0))throw new Exception("Movimento sem alteração incorreto.");ReorderPin(apps,1,0);if(string.Join("",apps.Select(a=>a.Name))!="BAC")throw new Exception("Falha ao mover para a esquerda.");ReorderPin(apps,0,2);if(string.Join("",apps.Select(a=>a.Name))!="ABC")throw new Exception("Falha ao mover para a direita.");System.IO.File.WriteAllText(System.IO.Path.Combine(Home,"pin-reorder-check.txt"),"Ordem, movimentos para início/fim e movimentos sem alteração verificados sem mudar os fixados do usuário.");}
 }
}
