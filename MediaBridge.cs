using System;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace FluentDock {
 public class MediaBridge {
  GlobalSystemMediaTransportControlsSessionManager manager;
  GlobalSystemMediaTransportControlsSession session;
  bool busy;
  public string Title="",Artist="";
  public bool Playing,Available;
  public string Error="";
  public BitmapSource Artwork;
  public int ArtworkVersion;
  string artworkKey="";
  static async Task<T> Read<T>(IAsyncOperation<T> operation){try{var watch=Stopwatch.StartNew();while(operation.Status==AsyncStatus.Started){if(watch.ElapsedMilliseconds>5000){operation.Cancel();throw new TimeoutException("A sessão de mídia não respondeu.");}await Task.Delay(50);}if(operation.Status!=AsyncStatus.Completed)throw new InvalidOperationException("Operação de mídia indisponível.");return operation.GetResults();}finally{operation.Close();}}
  public async Task Refresh(){
   if(busy)return;busy=true;
   try{
    Error="";if(manager==null)manager=await Read(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());session=manager.GetCurrentSession();Available=session!=null;
    if(!Available){Title="";Artist="";Playing=false;Artwork=null;artworkKey="";return;}
    var properties=await Read(session.TryGetMediaPropertiesAsync());Title=properties.Title??"";Artist=properties.Artist??"";Playing=session.GetPlaybackInfo().PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
    string key=session.SourceAppUserModelId+"|"+Title+"|"+Artist;
    if(key!=artworkKey){artworkKey=key;Artwork=null;ArtworkVersion++;try{if(properties.Thumbnail!=null){using(var stream=await Read(properties.Thumbnail.OpenReadAsync())){if(stream.Size>0&&stream.Size<=5*1024*1024){using(var input=stream.GetInputStreamAt(0))using(var reader=new DataReader(input)){uint loaded=await Read<uint>(reader.LoadAsync((uint)stream.Size));var bytes=new byte[loaded];reader.ReadBytes(bytes);using(var memory=new MemoryStream(bytes)){var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=memory;image.DecodePixelWidth=80;image.EndInit();image.Freeze();Artwork=image;}}}}}}catch{Artwork=null;}}
   }catch(Exception ex){Available=false;Error=ex.Message;}finally{busy=false;}
  }
  public async Task Toggle(){try{if(session!=null)await Read(session.TryTogglePlayPauseAsync());}catch{}await Refresh();}
  public async Task Previous(){try{if(session!=null)await Read(session.TrySkipPreviousAsync());}catch{}await Refresh();}
  public async Task Next(){try{if(session!=null)await Read(session.TrySkipNextAsync());}catch{}await Refresh();}
 }
}
