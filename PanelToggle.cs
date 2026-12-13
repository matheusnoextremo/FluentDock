using System;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using System.ComponentModel;

namespace FluentDock {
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
   // Closed is dispatched after the popup window is destroyed and can be
   // later than the anchor's Click. Observe IsOpen synchronously instead.
   var descriptor=DependencyPropertyDescriptor.FromProperty(property,panel.GetType());
   EventHandler changed=null;
   changed=(s,e)=>{
    if((bool)panel.GetValue(property))return;
    descriptor.RemoveValueChanged(panel,changed);
    if(!(panel.Tag is bool))RememberPanelDismiss(anchor);
    if(cleanup!=null)cleanup();
   };
   descriptor.AddValueChanged(panel,changed);
  }
  void ToggleOptions(){
   CloseSystemPanel();if(dockMenu!=null)dockMenu.IsOpen=false;
   if(options!=null&&options.IsVisible){options.Close();return;}
   ShowOptions();
  }
 }
}
