using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace BifrostBar {
 public class WifiNetwork {public Guid Interface;public string Name,Profile;public uint Signal;public bool Connected,Secured,Connectable;}
 public sealed class WifiClient:IDisposable {
  IntPtr handle;
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct WifiInterface {public Guid Id;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Description;public int State;}
  [StructLayout(LayoutKind.Sequential)]struct Ssid {public uint Length;[MarshalAs(UnmanagedType.ByValArray,SizeConst=32)]public byte[] Data;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Available { [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Profile;public Ssid Ssid;public uint Bss,Bssids;public int Connectable;public uint Reason,Phys;[MarshalAs(UnmanagedType.ByValArray,SizeConst=8)]public uint[] Types;public int More;public uint Signal;public int Security;public uint Auth,Cipher,Flags,Reserved;}
  [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Connection {public int Mode;[MarshalAs(UnmanagedType.LPWStr)]public string Profile;public IntPtr Ssid,Bssid;public int Bss;public uint Flags;}
  [DllImport("wlanapi.dll")]static extern uint WlanOpenHandle(uint version,IntPtr reserved,out uint negotiated,out IntPtr handle);
  [DllImport("wlanapi.dll")]static extern uint WlanCloseHandle(IntPtr handle,IntPtr reserved);
  [DllImport("wlanapi.dll")]static extern uint WlanEnumInterfaces(IntPtr handle,IntPtr reserved,out IntPtr interfaces);
  [DllImport("wlanapi.dll")]static extern uint WlanGetAvailableNetworkList(IntPtr handle,ref Guid id,uint flags,IntPtr reserved,out IntPtr networks);
  [DllImport("wlanapi.dll")]static extern uint WlanConnect(IntPtr handle,ref Guid id,ref Connection connection,IntPtr reserved);
  [DllImport("wlanapi.dll")]static extern uint WlanDisconnect(IntPtr handle,ref Guid id,IntPtr reserved);
  [DllImport("wlanapi.dll")]static extern void WlanFreeMemory(IntPtr memory);
  static void Check(uint result){if(result!=0)throw new System.ComponentModel.Win32Exception((int)result);}
  public WifiClient(){uint version;Check(WlanOpenHandle(2,IntPtr.Zero,out version,out handle));}
  public List<WifiNetwork> Networks(){var list=new List<WifiNetwork>();IntPtr interfaces;Check(WlanEnumInterfaces(handle,IntPtr.Zero,out interfaces));try{int count=Marshal.ReadInt32(interfaces);for(int i=0;i<count;i++){var iface=(WifiInterface)Marshal.PtrToStructure(IntPtr.Add(interfaces,8+i*Marshal.SizeOf(typeof(WifiInterface))),typeof(WifiInterface));IntPtr networks;Check(WlanGetAvailableNetworkList(handle,ref iface.Id,0,IntPtr.Zero,out networks));try{int n=Marshal.ReadInt32(networks);for(int j=0;j<n;j++){var network=(Available)Marshal.PtrToStructure(IntPtr.Add(networks,8+j*Marshal.SizeOf(typeof(Available))),typeof(Available));list.Add(new WifiNetwork{Interface=iface.Id,Name=Encoding.UTF8.GetString(network.Ssid.Data,0,(int)Math.Min(32,network.Ssid.Length)),Profile=network.Profile,Signal=network.Signal,Connected=(network.Flags&1)!=0,Connectable=network.Connectable!=0,Secured=network.Security!=0});}}finally{WlanFreeMemory(networks);}}}finally{WlanFreeMemory(interfaces);}return list;}
  public void Connect(WifiNetwork network){if(string.IsNullOrEmpty(network.Profile))throw new InvalidOperationException("Esta rede ainda não tem um perfil salvo. Cadastre-a nas configurações avançadas.");var connection=new Connection{Mode=0,Profile=network.Profile,Bss=1};var id=network.Interface;Check(WlanConnect(handle,ref id,ref connection,IntPtr.Zero));}
  public void Disconnect(WifiNetwork network){var id=network.Interface;Check(WlanDisconnect(handle,ref id,IntPtr.Zero));}
  public void Dispose(){if(handle!=IntPtr.Zero){WlanCloseHandle(handle,IntPtr.Zero);handle=IntPtr.Zero;}}
 }
}
