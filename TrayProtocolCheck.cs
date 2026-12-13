using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FluentDock {
 public sealed class TrayProtocolCheck:NativeWindow,IDisposable {
  const uint Callback=0x8501;
  bool received;uint expectedVersion;
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct NotifyData {public uint Size;public IntPtr Owner;public uint Uid,Flags,Callback;public IntPtr Icon;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Tip;public uint State,StateMask;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Info;public uint Version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=64)]public string InfoTitle;public uint InfoFlags;public Guid Guid;public IntPtr Balloon;}
  [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern bool Shell_NotifyIcon(uint command,ref NotifyData data);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern uint RegisterWindowMessage(string name);
  [DllImport("user32.dll")]static extern IntPtr SendMessageTimeout(IntPtr hwnd,uint message,IntPtr wp,IntPtr lp,uint flags,uint timeout,out IntPtr result);
  NotifyData data;
  public TrayProtocolCheck(){CreateHandle(new CreateParams{ClassName="STATIC",Caption="FluentDock callback probe",Parent=new IntPtr(-3)});data=new NotifyData{Size=(uint)Marshal.SizeOf(typeof(NotifyData)),Owner=Handle,Uid=4242,Flags=1|2|4|32,Callback=Callback,Icon=System.Drawing.SystemIcons.Application.Handle,Tip="FluentDock callback probe",Guid=new Guid("CA9D4E4F-B4B1-499A-A835-2FC4F4AB654B")};}
  protected override void WndProc(ref Message message){if((uint)message.Msg==Callback){uint value=unchecked((uint)message.LParam.ToInt64());if((expectedVersion==4&&(value&0xffff)==0x7b&&(value>>16)==4242)||(expectedVersion==3&&value==0x7b&&message.WParam.ToInt64()==4242)||(expectedVersion==0&&value==0x205&&message.WParam.ToInt64()==4242))received=true;}base.WndProc(ref message);}
  public static void Run(string output){using(var probe=new TrayProtocolCheck()){var host=FindWindow("Shell_TrayWnd","FluentDock notification receiver");if(host==IntPtr.Zero)throw new InvalidOperationException("Receptor da barra não está ativo.");var registration=probe.data;if(!Shell_NotifyIcon(0,ref registration))throw new InvalidOperationException("Registro do ícone de teste falhou.");foreach(uint version in new uint[]{4,3,0}){probe.expectedVersion=version;probe.received=false;registration.Version=version;if(!Shell_NotifyIcon(4,ref registration))throw new InvalidOperationException("Versão do ícone não aceita: "+version);IntPtr result;SendMessageTimeout(host,RegisterWindowMessage("FluentDock.TrayProtocolProbe"),probe.Handle,IntPtr.Zero,2,2000,out result);var until=DateTime.UtcNow.AddSeconds(2);while(!probe.received&&DateTime.UtcNow<until){Application.DoEvents();System.Threading.Thread.Sleep(10);}if(!probe.received)throw new InvalidOperationException("Callback de botão direito não chegou: versão "+version);}System.IO.File.WriteAllText(output,"Ícone real registrado por Shell_NotifyIcon; callbacks de botão direito nas versões 0, 3 e 4 recebidos com o identificador correto. Nenhum menu de aplicativo do usuário foi acionado.");}}
  public void Dispose(){Shell_NotifyIcon(2,ref data);DestroyHandle();}
 }
}
