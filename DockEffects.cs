using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace FluentDock {
 // Fractional per-monitor layout rounding can produce a layout clip even when
 // ClipToBounds is false. Magnified content must keep its drawing above the row.
 public class OverflowButton:Button {protected override Geometry GetLayoutClip(Size slot){return ClipToBounds?base.GetLayoutClip(slot):null;}}
 public class OverflowBorder:Border {protected override Geometry GetLayoutClip(Size slot){return ClipToBounds?base.GetLayoutClip(slot):null;}}
 public class OverflowViewbox:Viewbox {protected override Geometry GetLayoutClip(Size slot){return ClipToBounds?base.GetLayoutClip(slot):null;}}
 public partial class Dock {
  const double HoverHeadroom=36;
  readonly Dictionary<ImageSource,Color> iconColors=new Dictionary<ImageSource,Color>();
  readonly List<MagnifiedIcon> magnified=new List<MagnifiedIcon>();
  class MagnifiedIcon {public Button Button;public FrameworkElement Content;public ScaleTransform Scale;public TranslateTransform Lift;public double Target=1,BaseWidth;}
  static Color Blend(Color a,Color b,double mix){return Color.FromRgb((byte)(a.R*(1-mix)+b.R*mix),(byte)(a.G*(1-mix)+b.G*mix),(byte)(a.B*(1-mix)+b.B*mix));}
  static Color DominantColor(BitmapSource source){
   var bins=new double[12];var red=new double[12];var green=new double[12];var blue=new double[12];
   var bitmap=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);int stride=bitmap.PixelWidth*4;var pixels=new byte[stride*bitmap.PixelHeight];bitmap.CopyPixels(pixels,stride,0);
   int step=Math.Max(1,bitmap.PixelWidth/48);
   for(int y=0;y<bitmap.PixelHeight;y+=step)for(int x=0;x<bitmap.PixelWidth;x+=step){int i=y*stride+x*4;double b=pixels[i]/255.0,g=pixels[i+1]/255.0,r=pixels[i+2]/255.0,alpha=pixels[i+3]/255.0;double max=Math.Max(r,Math.Max(g,b)),min=Math.Min(r,Math.Min(g,b)),delta=max-min;if(alpha<.35||max<.18||delta<.12)continue;double hue=max==r?(g-b)/delta:max==g?2+(b-r)/delta:4+(r-g)/delta;if(hue<0)hue+=6;int bin=Math.Min(11,(int)(hue*2));double weight=alpha*delta*delta;bins[bin]+=weight;red[bin]+=r*weight;green[bin]+=g*weight;blue[bin]+=b*weight;}
   int best=0;for(int i=1;i<12;i++)if(bins[i]>bins[best])best=i;
   if(bins[best]<.05)return Color.FromRgb(105,126,148);
   return Color.FromRgb((byte)(255*red[best]/bins[best]),(byte)(255*green[best]/bins[best]),(byte)(255*blue[best]/bins[best]));
  }
  Color IconColor(UIElement visual){var image=visual as Image;var source=image==null?null:image.Source as BitmapSource;Color color;if(source==null)return Color.FromRgb(105,126,148);if(iconColors.TryGetValue(source,out color))return color;try{color=DominantColor(source);}catch{color=Color.FromRgb(105,126,148);}iconColors[source]=color;return color;}
  Border ColoredIconTile(UIElement icon){var tint=IconColor(icon);var top=Blend(tint,Colors.White,.28);var bottom=Blend(tint,Color.FromRgb(12,18,28),.32);var edge=Blend(tint,Colors.White,.60);Brush fill=new SolidColorBrush(Blend(tint,Color.FromRgb(28,34,42),.30));if(prefs.GlassIcons)fill=new LinearGradientBrush(Color.FromArgb(178,top.R,top.G,top.B),Color.FromArgb(78,bottom.R,bottom.G,bottom.B),90);return new Border{Width=prefs.IconSize+4,Height=prefs.IconSize+4,CornerRadius=new CornerRadius(9),Background=fill,BorderBrush=new LinearGradientBrush(Color.FromArgb(195,edge.R,edge.G,edge.B),Color.FromArgb(45,tint.R,tint.G,tint.B),90),BorderThickness=new Thickness(.8),VerticalAlignment=VerticalAlignment.Center,Child=icon,ClipToBounds=false};}
  void RegisterMagnifier(Button button,FrameworkElement content){var scale=new ScaleTransform(1,1);var lift=new TranslateTransform();var transforms=new TransformGroup();transforms.Children.Add(scale);transforms.Children.Add(lift);content.RenderTransformOrigin=new Point(.5,.65);content.RenderTransform=transforms;button.ClipToBounds=false;magnified.Add(new MagnifiedIcon{Button=button,Content=content,Scale=scale,Lift=lift,BaseWidth=button.Width});}
  static double HoverScale(double distance){double strength=Math.Max(0,1-Math.Abs(distance)/90);return 1+.60*strength*strength;}
  void AnimateValue(Animatable target,DependencyProperty property,double value,bool immediate){if(immediate){target.BeginAnimation(property,null);target.SetValue(property,value);return;}target.BeginAnimation(property,new DoubleAnimation(value,TimeSpan.FromMilliseconds(150)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}});}
  void SetMagnification(MagnifiedIcon item,double scale,bool immediate){if(!immediate&&Math.Abs(item.Target-scale)<.015)return;item.Target=scale;AnimateValue(item.Scale,ScaleTransform.ScaleXProperty,scale,immediate);AnimateValue(item.Scale,ScaleTransform.ScaleYProperty,scale,immediate);AnimateValue(item.Lift,TranslateTransform.YProperty,-9*(scale-1)/.6,immediate);double width=item.BaseWidth+prefs.IconSize*(scale-1)*.90;if(immediate){item.Button.BeginAnimation(WidthProperty,null);item.Button.Width=width;}else item.Button.BeginAnimation(WidthProperty,new DoubleAnimation(width,TimeSpan.FromMilliseconds(150)){EasingFunction=new SineEase{EasingMode=EasingMode.EaseOut}});Panel.SetZIndex(item.Button,(int)((scale-1)*100));}
  void MagnifyAt(double x,bool immediate=false){foreach(var item in magnified){double center=item.Button.TranslatePoint(new Point(item.Button.ActualWidth/2,0),row).X;SetMagnification(item,prefs.AnimateIcons?HoverScale(x-center):1,immediate);}}
  void WriteHoverGeometry(){var list=new List<object>();if(magnified.Count>1){DependencyObject visual=magnified[1].Content;while(visual!=null){var element=visual as FrameworkElement;var clip=VisualTreeHelper.GetClip((Visual)visual);var layout=element==null?null:System.Windows.Controls.Primitives.LayoutInformation.GetLayoutClip(element);list.Add(new{Type=visual.GetType().Name,Width=element==null?0:element.ActualWidth,Height=element==null?0:element.ActualHeight,Clip=clip==null?"none":clip.Bounds.ToString(),LayoutClip=layout==null?"none":layout.Bounds.ToString(),Bounds=element==null?"":element.TransformToAncestor(this).TransformBounds(new Rect(new Size(element.ActualWidth,element.ActualHeight))).ToString()});visual=VisualTreeHelper.GetParent(visual);}}System.IO.File.WriteAllText(System.IO.Path.Combine(Home,"hover-geometry.json"),Json.Serialize(list));}
  void ResetMagnification(){foreach(var item in magnified)SetMagnification(item,1,false);}
 }
}
