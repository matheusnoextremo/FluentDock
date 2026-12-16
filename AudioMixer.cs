using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace BifrostBar {
 [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class MMDevices {}
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMMDevices {
  [PreserveSig]int EnumAudioEndpoints(int flow,uint mask,out IntPtr devices);
  [PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out IMMDevice device);
 }
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMMDevice {
  [PreserveSig]int Activate(ref Guid id,uint context,IntPtr parameters,[MarshalAs(UnmanagedType.IUnknown)]out object value);
 }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IEndpointVolume {
  [PreserveSig]int RegisterControlChangeNotify(IntPtr callback);[PreserveSig]int UnregisterControlChangeNotify(IntPtr callback);[PreserveSig]int GetChannelCount(out uint count);
  [PreserveSig]int SetMasterVolumeLevel(float value,ref Guid context);[PreserveSig]int SetMasterVolumeLevelScalar(float value,ref Guid context);
  [PreserveSig]int GetMasterVolumeLevel(out float value);[PreserveSig]int GetMasterVolumeLevelScalar(out float value);
  [PreserveSig]int SetChannelVolumeLevel(uint channel,float value,ref Guid context);[PreserveSig]int SetChannelVolumeLevelScalar(uint channel,float value,ref Guid context);
  [PreserveSig]int GetChannelVolumeLevel(uint channel,out float value);[PreserveSig]int GetChannelVolumeLevelScalar(uint channel,out float value);
  [PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);[PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
 }
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ISessionManager {
  [PreserveSig]int GetAudioSessionControl(IntPtr id,uint flags,out IntPtr control);[PreserveSig]int GetSimpleAudioVolume(IntPtr id,uint flags,out IntPtr volume);
  [PreserveSig]int GetSessionEnumerator(out ISessionEnumerator enumerator);
 }
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ISessionEnumerator {
  [PreserveSig]int GetCount(out int count);[PreserveSig]int GetSession(int index,out ISessionControl session);
 }
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ISessionControl {
  [PreserveSig]int GetState(out int state);[PreserveSig]int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)]out string name);[PreserveSig]int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)]string name,ref Guid context);
  [PreserveSig]int GetIconPath([MarshalAs(UnmanagedType.LPWStr)]out string path);[PreserveSig]int SetIconPath([MarshalAs(UnmanagedType.LPWStr)]string path,ref Guid context);
  [PreserveSig]int GetGroupingParam(out Guid grouping);[PreserveSig]int SetGroupingParam(ref Guid grouping,ref Guid context);[PreserveSig]int RegisterAudioSessionNotification(IntPtr callback);[PreserveSig]int UnregisterAudioSessionNotification(IntPtr callback);
  [PreserveSig]int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string value);[PreserveSig]int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string value);[PreserveSig]int GetProcessId(out uint pid);[PreserveSig]int IsSystemSoundsSession();[PreserveSig]int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)]bool optOut);
 }
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ISessionVolume {
  [PreserveSig]int SetMasterVolume(float value,ref Guid context);[PreserveSig]int GetMasterVolume(out float value);[PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);[PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
 }
 public class MixerChannel {
  public string Name;public Func<float> Read;public Action<float> Write;public Func<bool> Muted;public Action<bool> Mute;
 }
 public sealed class AudioMixer:IDisposable {
  readonly List<object> owned=new List<object>();public readonly List<MixerChannel> Channels=new List<MixerChannel>();public MixerChannel Master;
  static Guid context=new Guid("29B0B727-85D8-4231-8438-09C71F233F39");
  static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
  T Keep<T>(T value){owned.Add(value);return value;}
  public AudioMixer(){try{
   var enumerator=Keep((IMMDevices)new MMDevices());IMMDevice device;Check(enumerator.GetDefaultAudioEndpoint(0,1,out device));Keep(device);
   object endpoint;Guid id=typeof(IEndpointVolume).GUID;Check(device.Activate(ref id,23,IntPtr.Zero,out endpoint));Keep(endpoint);var volume=(IEndpointVolume)endpoint;
   Master=new MixerChannel{Name="Volume geral",Read=()=>{float v;Check(volume.GetMasterVolumeLevelScalar(out v));return v;},Write=v=>Check(volume.SetMasterVolumeLevelScalar(v,ref context)),Muted=()=>{bool m;Check(volume.GetMute(out m));return m;},Mute=m=>Check(volume.SetMute(m,ref context))};
   object manager;id=typeof(ISessionManager).GUID;Check(device.Activate(ref id,23,IntPtr.Zero,out manager));Keep(manager);ISessionEnumerator sessions;Check(((ISessionManager)manager).GetSessionEnumerator(out sessions));Keep(sessions);int count;Check(sessions.GetCount(out count));
   for(int i=0;i<count;i++){ISessionControl control;Check(sessions.GetSession(i,out control));Keep(control);int state;Check(control.GetState(out state));if(state==2)continue;uint pid;Check(control.GetProcessId(out pid));string name;if(control.IsSystemSoundsSession()==0)name="Sons do sistema";else{string path=ShellBridge.ProcessPath(pid);name=string.IsNullOrEmpty(path)?"Aplicativo "+pid:ShellBridge.ExecutableName(path);}var simple=(ISessionVolume)control;
    Channels.Add(new MixerChannel{Name=name,Read=()=>{float v;Check(simple.GetMasterVolume(out v));return v;},Write=v=>Check(simple.SetMasterVolume(v,ref context)),Muted=()=>{bool m;Check(simple.GetMute(out m));return m;},Mute=m=>Check(simple.SetMute(m,ref context))});
   }
  }catch{Dispose();throw;}}
  public void Dispose(){for(int i=owned.Count-1;i>=0;i--)try{if(Marshal.IsComObject(owned[i]))Marshal.ReleaseComObject(owned[i]);}catch{}owned.Clear();}
 }
}
