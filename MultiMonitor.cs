using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;

namespace BifrostBar {
 public partial class Dock {
  static readonly List<Dock> displays=new List<Dock>();
  static bool changingDisplays,closingDisplays;
  static uint? sessionNativeState;
  string fixedMonitor;
  bool shellIntegrationReady;
  int shellStartRetries;
  void StartShellIntegration(){if(quitting||paused||previewMode||shellIntegrationReady)return;if(ShellBridge.Taskbars().Count==0){if(++shellStartRetries>20){Log("A barra do Windows não ficou disponível para iniciar o BifrostBar.");Quit();return;}var retry=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};retry.Tick+=(s,e)=>{retry.Stop();StartShellIntegration();};retry.Start();return;}if(importPins)ImportWindowsPins();replacement=NewReplacement();CreateTray();shellIntegrationReady=true;Tick();if(quitting)return;Save();TrayBridge.Start();Log("Barra v0.2.0 iniciada em "+SelectedScreen().DeviceName);}
  static uint NativeStateNow(){var bars=ShellBridge.Taskbars();return bars.Count>0?ShellBridge.State(bars[0]):0;}
  TaskbarReplacement NewReplacement(){return new TaskbarReplacement(new WindowInteropHelper(this).Handle,SelectedScreen(),sessionNativeState,prefs.AllMonitors,false);}
  static System.Windows.Forms.Screen[] DisplayTargets(Preferences p){var all=System.Windows.Forms.Screen.AllScreens.OrderByDescending(s=>s.Primary).ThenBy(s=>s.Bounds.Left).ToArray();return p.AllMonitors?all:new[]{all.FirstOrDefault(s=>s.DeviceName==p.MonitorDevice)??System.Windows.Forms.Screen.PrimaryScreen};}
  static int VerifyDisplayTargets(){var all=DisplayTargets(new Preferences{AllMonitors=true});if(all.Length!=System.Windows.Forms.Screen.AllScreens.Length||all.Select(s=>s.DeviceName).Distinct().Count()!=all.Length)throw new Exception("Falha ao selecionar todos os monitores.");var chosen=all.Last();var single=DisplayTargets(new Preferences{MonitorDevice=chosen.DeviceName});if(single.Length!=1||single[0].DeviceName!=chosen.DeviceName)throw new Exception("Falha na seleção de monitor individual.");var fallback=DisplayTargets(new Preferences{MonitorDevice="monitor-ausente"});if(fallback.Length!=1||!fallback[0].Primary)throw new Exception("Falha no retorno ao monitor principal.");return 3;}
  static void ApplyDisplayLayout(Preferences shared,Dock seed){
   if(changingDisplays||closingDisplays)return;changingDisplays=true;
   try{
    foreach(var old in displays.OrderBy(d=>d.SelectedScreen().Primary).ToArray())old.Close();
    displays.Clear();sessionNativeState=NativeStateNow();
    var targets=DisplayTargets(shared);
    for(int i=0;i<targets.Length;i++){var bar=i==0&&seed!=null?seed:new Dock(false,shared,targets[i].DeviceName);bar.fixedMonitor=targets[i].DeviceName;displays.Add(bar);}
    Application.Current.MainWindow=displays[0];
    foreach(var bar in displays)bar.Show();
   }finally{changingDisplays=false;}
  }
  void SelectDisplayMode(bool all,string device){prefs.AllMonitors=all;if(device!=null)prefs.MonitorDevice=device;Save();if(previewMode)return;var shared=prefs;Dispatcher.BeginInvoke(new Action(()=>ApplyDisplayLayout(shared,null)));}
  void SyncDisplays(){if(changingDisplays||closingDisplays)return;foreach(var other in displays.ToArray())if(other!=this&&!other.quitting){other.Rebuild();other.CenterDock();if(other.options!=null)MacOwnFrame.Apply(other.options,prefs.MacWindowStyle);}}
  static void PauseDisplays(){WindowAppearance.Pause();WindowTracker.Stop();StopLockKeyWatcher();TrayBridge.Stop();foreach(var bar in displays.OrderBy(d=>d.SelectedScreen().Primary)){bar.paused=true;bar.CloseLockNotice();bar.CloseWindowPreviews();if(bar.dockMenu!=null)bar.dockMenu.IsOpen=false;if(bar.windowPicker!=null)bar.windowPicker.IsOpen=false;bar.CloseSystemPanel();bar.Hide();if(bar.replacement!=null){bar.replacement.Dispose();bar.replacement=null;}if(bar.tray!=null)bar.tray.Visible=bar==displays[0];}}
  static void ResumeDisplays(){sessionNativeState=NativeStateNow();foreach(var bar in displays){if(!bar.paused)continue;bar.paused=false;if(bar.tray!=null)bar.tray.Visible=false;bar.replacement=bar.NewReplacement();}StartWindowTracking();foreach(var bar in displays)bar.Tick();StartLockKeyWatcher();TrayBridge.Start();if(displays.Count>0)WindowAppearance.Configure(displays[0].prefs);}
  static void QuitDisplays(){if(closingDisplays)return;closingDisplays=true;WindowAppearance.Stop();WindowTracker.Stop();StopLockKeyWatcher();TrayBridge.Stop();try{if(displays.Count>0)displays[0].Save();foreach(var bar in displays.OrderBy(d=>d.SelectedScreen().Primary).ToArray())bar.Close();displays.Clear();}finally{Application.Current.Shutdown();}}
 }
}
