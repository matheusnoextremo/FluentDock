using System;
using System.IO;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace BifrostBar {
 public static class Branding {
  static BitmapImage image;
  static System.Drawing.Icon trayIcon;
  public static BitmapImage Image {get{if(image==null)using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("BifrostBar.AppIcon.png")){if(stream==null)throw new InvalidOperationException("Ícone do BifrostBar não encontrado.");image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.DecodePixelWidth=256;image.StreamSource=stream;image.EndInit();image.Freeze();}return image;}}
  public static System.Drawing.Icon TrayIcon {get{if(trayIcon==null)using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("BifrostBar.AppIcon.ico"))using(var original=new System.Drawing.Icon(stream,32,32))trayIcon=(System.Drawing.Icon)original.Clone();return trayIcon;}}
  public static void Check(string path){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("BifrostBar.AppIcon.ico")){var decoder=BitmapDecoder.Create(stream,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);if(decoder.Frames.Count!=7||TrayIcon.Width!=32||Image.PixelWidth!=256)throw new InvalidOperationException("Recurso de ícone incompleto.");File.WriteAllText(path,"Ícone incorporado: imagem de 256 px, sete tamanhos no ICO e ícone de bandeja de 32 px carregados.");}}
 }
}
