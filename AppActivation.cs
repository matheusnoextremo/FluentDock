using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;

namespace BifrostBar {
 public class AppInstanceInfo {public int ProcessId{get;set;}public long StartedUtcTicks{get;set;}}
 public partial class Dock {
  static EventWaitHandle openSignal;
  static readonly string InstanceInfoPath=Path.Combine(Home,"app-instance.json");
  static void RegisterAppInstance(){Directory.CreateDirectory(Home);using(var process=Process.GetCurrentProcess())File.WriteAllText(InstanceInfoPath,Json.Serialize(new AppInstanceInfo{ProcessId=process.Id,StartedUtcTicks=process.StartTime.ToUniversalTime().Ticks}));openSignal=new EventWaitHandle(false,EventResetMode.AutoReset,"Local\\BifrostBar.Open");}
  static bool SignalExistingApp(){for(int attempt=0;attempt<8;attempt++){try{using(var signal=EventWaitHandle.OpenExisting("Local\\BifrostBar.Open")){try{var info=Json.Deserialize<AppInstanceInfo>(File.ReadAllText(InstanceInfoPath));using(var owner=Process.GetProcessById(info.ProcessId))using(var self=Process.GetCurrentProcess())if(owner.StartTime.ToUniversalTime().Ticks==info.StartedUtcTicks&&String.Equals(owner.MainModule.FileName,self.MainModule.FileName,StringComparison.OrdinalIgnoreCase))ShellBridge.AllowForegroundProcess(owner.Id);}catch{}signal.Set();return true;}}catch(WaitHandleCannotBeOpenedException){Thread.Sleep(100);}}return false;}
  static void OpenAppSettings(){var cursor=System.Windows.Forms.Cursor.Position;var available=displays.Where(d=>ShellBridge.FullscreenCover(d.SelectedBounds())==IntPtr.Zero).ToList();var target=available.FirstOrDefault(d=>d.options!=null&&d.options.IsVisible)??available.FirstOrDefault(d=>d.SelectedScreen().Bounds.Contains(cursor))??available.FirstOrDefault()??displays.FirstOrDefault();if(target==null)return;if(displays.Any(d=>d.paused))ResumeDisplays();target.ShowOptions();if(target.options!=null){if(target.options.WindowState==WindowState.Minimized)target.options.WindowState=WindowState.Normal;target.options.Show();target.options.Activate();}Log("Solicitação de abertura atendida.");}
 }
}
