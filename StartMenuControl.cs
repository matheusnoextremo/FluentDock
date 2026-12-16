using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace BifrostBar {
 public static class StartMenuControl {
  [ComImport,Guid("7E5FE3D9-985F-4908-91F9-EE19F9FD1514")]class AppVisibility {}
  [ComImport,Guid("2246EA2D-CAEA-4444-A3C4-6DE827E44313"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAppVisibility {
   [PreserveSig]int GetAppVisibilityOnMonitor(IntPtr monitor,out int mode);
   [PreserveSig]int IsLauncherVisible([MarshalAs(UnmanagedType.Bool)]out bool visible);
  }
  [StructLayout(LayoutKind.Sequential)]struct Keyboard {public ushort Key,Scan;public uint Flags,Time;public IntPtr Extra;}
  [StructLayout(LayoutKind.Sequential)]struct Mouse {public int X,Y;public uint Data,Flags,Time;public IntPtr Extra;}
  [StructLayout(LayoutKind.Explicit)]struct InputData {[FieldOffset(0)]public Keyboard Keyboard;[FieldOffset(0)]public Mouse Mouse;}
  [StructLayout(LayoutKind.Sequential)]struct Input {public uint Type;public InputData Data;}
  [DllImport("user32.dll",SetLastError=true)]static extern uint SendInput(uint count,Input[] inputs,int size);
  [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
  static IAppVisibility visibility;
  static bool visibilityAttempted,pointerPending,pointerCloses,awaitingOpen,closeWhenVisible;
  static DateTime lastSeen=DateTime.MinValue,lastRequest=DateTime.MinValue;
  static DispatcherTimer pendingClose;
  public static string LastError="",LastAction="Nenhum clique";
  public static bool Visible(){try{if(!visibilityAttempted){visibilityAttempted=true;visibility=(IAppVisibility)new AppVisibility();}bool visible;if(visibility!=null&&visibility.IsLauncherVisible(out visible)>=0&&visible)return true;}catch{}return ShellBridge.ForegroundProcess().Equals("StartMenuExperienceHost",StringComparison.OrdinalIgnoreCase);}
  public static void Observe(){if(Visible()){lastSeen=DateTime.UtcNow;awaitingOpen=false;}else if((DateTime.UtcNow-lastRequest).TotalMilliseconds>1200)awaitingOpen=false;}
  public static void CaptureClick(){pointerCloses=Visible()||(DateTime.UtcNow-lastSeen).TotalMilliseconds<350;pointerPending=true;}
  public static bool ShouldClose(bool visible,bool captured,bool closes,double elapsed){return visible||(captured?closes:elapsed<350);}
  static Input[] ToggleInputs(){return new[]{new Input{Type=1,Data=new InputData{Keyboard=new Keyboard{Key=0x5b,Flags=1}}},new Input{Type=1,Data=new InputData{Keyboard=new Keyboard{Key=0x5b,Flags=3}}}};}
  static bool ToggleFromUserClick(){
   foreach(int key in new[]{0x10,0x11,0x12,0x5b,0x5c})if((GetAsyncKeyState(key)&0x8000)!=0){LastError="Uma tecla modificadora está pressionada; o atalho não foi enviado.";return false;}
   var inputs=ToggleInputs();uint sent=SendInput(2,inputs,Marshal.SizeOf(typeof(Input)));if(sent!=2){int error=Marshal.GetLastWin32Error();if(sent==1)SendInput(1,new[]{inputs[1]},Marshal.SizeOf(typeof(Input)));LastError="O acionamento do Iniciar não foi aceito: "+sent+"/2; código "+error;return false;}LastError="";return true;
  }
  public static bool Click(){bool visible=Visible();bool close=ShouldClose(visible,pointerPending,pointerCloses,(DateTime.UtcNow-lastSeen).TotalMilliseconds);pointerPending=false;
   if(close){lastSeen=DateTime.MinValue;LastAction="Fechar";if(visible){awaitingOpen=false;return ToggleFromUserClick();}if(awaitingOpen&&(DateTime.UtcNow-lastRequest).TotalMilliseconds<1200){closeWhenVisible=true;QueueClose();}else LastAction="Já fechado pelo clique externo";return true;}
   closeWhenVisible=false;LastAction="Abrir";if(!ToggleFromUserClick())return false;awaitingOpen=true;lastRequest=DateTime.UtcNow;lastSeen=lastRequest;return true;
  }
  static void QueueClose(){if(pendingClose==null){pendingClose=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(40)};pendingClose.Tick+=(s,e)=>{if(!closeWhenVisible||(DateTime.UtcNow-lastRequest).TotalMilliseconds>1200){closeWhenVisible=false;pendingClose.Stop();return;}if(Visible()){closeWhenVisible=false;pendingClose.Stop();awaitingOpen=false;LastAction="Fechar após abertura pendente";ToggleFromUserClick();}};}pendingClose.Start();}
  public static object Status(){bool visible=Visible();return new{Available=true,Method="Tecla Windows no clique do usuário",Visible=visible,VisibilityApiAvailable=visibility!=null,InputSize=Marshal.SizeOf(typeof(Input)),LastAction=LastAction,LastError=LastError};}
  public static void Verify(){var inputs=ToggleInputs();if(Marshal.SizeOf(typeof(Input))!=(IntPtr.Size==8?40:28)||inputs.Length!=2||inputs[0].Type!=1||inputs[0].Data.Keyboard.Key!=0x5b||inputs[0].Data.Keyboard.Flags!=1||inputs[1].Data.Keyboard.Key!=0x5b||inputs[1].Data.Keyboard.Flags!=3)throw new InvalidOperationException("Pacote de entrada do Iniciar incorreto.");if(!ShouldClose(true,true,true,500)||!ShouldClose(false,true,true,800)||ShouldClose(false,true,false,500)||ShouldClose(false,false,false,500)||!ShouldClose(false,false,false,100))throw new InvalidOperationException("Decisão de abrir/fechar Iniciar incorreta.");}
 }
}
