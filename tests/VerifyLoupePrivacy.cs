using System;using System.Drawing;using System.Drawing.Imaging;using System.IO;using System.Reflection;using System.Collections;using System.Windows.Forms;
public class VerifyLoupePrivacy {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,flags).Invoke(s,args);}
 static object Get(Studio s,string name){return typeof(Studio).GetField(name,flags).GetValue(s);}
 static Bitmap Pattern(){var b=new Bitmap(512,320);using(var g=Graphics.FromImage(b))g.Clear(Color.White);for(int y=64;y<160;y++)for(int x=64;x<160;x++)b.SetPixel(x,y,(x+y)%2==0?Color.Black:Color.White);return b;}
 static double Contrast(Bitmap b,Point center){double sum=0;int count=0;for(int y=center.Y-12;y<center.Y+12;y++)for(int x=center.X-12;x<center.X+12;x++){sum+=Math.Abs(b.GetPixel(x,y).R-b.GetPixel(x+1,y).R);count++;}return sum/count;}
 static void MustStayBlurred(Bitmap b,Point center,string stage){double contrast=Contrast(b,center);if(contrast>12||Math.Abs(b.GetPixel(center.X,center.Y).R-128)>8)throw new Exception(stage+" : flou absent ou damier original révélé (contraste "+contrast.ToString("0.0")+")");}
 [STAThread]public static void Main(){
  WindowCapture.EnableDpi();Application.EnableVisualStyles();
  using(var s=new Studio()){
   Call(s,"SetPhoto",Pattern());var marks=(IList)Get(s,"marks");var lens=new Mark(){Kind="Loupe",X=352,Y=160,SX=112,SY=112,Size=128,Zoom=2,InPlace=false,Link=false};marks.Add(lens);
   using(var clear=(Bitmap)Call(s,"Render"))if(Contrast(clear,new Point(352,160))<20)throw new Exception("Mire non sensible à une révélation");
   var blur=new Mark(){Kind="Flou local",X=64,Y=64,BX=160,BY=160,BlurSigma=3};
   foreach(bool before in new[]{true,false}){
    marks.Clear();if(before)marks.Add(blur);marks.Add(lens);if(!before)marks.Add(blur);
    Call(s,"PreparePanPreview");MustStayBlurred((Bitmap)Get(s,"cachedPanPreview"),new Point(352,160),"Aperçu de déplacement");
    using(var rendered=(Bitmap)Call(s,"Render"))using(var stream=new MemoryStream()){rendered.Save(stream,ImageFormat.Png);stream.Position=0;using(var png=new Bitmap(stream))MustStayBlurred(png,new Point(352,160),"PNG");}
    var data=(DataObject)Call(s,"BuildImageClipboard");using(var bitmap=(Bitmap)data.GetData(DataFormats.Bitmap))MustStayBlurred(bitmap,new Point(352,160),"Presse-papiers Bitmap");using(var pngStream=(MemoryStream)data.GetData("PNG"))using(var bitmap=new Bitmap(pngStream))MustStayBlurred(bitmap,new Point(352,160),"Presse-papiers PNG");
    var canvas=(Control)Get(s,"canvas");canvas.Size=new Size(850,600);foreach(float view in new[]{1f,1.5f}){Call(s,"ZoomAt",view,new Point(425,300));Call(s,"UpdateViewport");float scale=(float)Get(s,"scale"),ox=(float)Get(s,"ox"),oy=(float)Get(s,"oy");using(var displayed=new Bitmap(canvas.Width,canvas.Height)){canvas.DrawToBitmap(displayed,canvas.ClientRectangle);MustStayBlurred(displayed,new Point((int)(352*scale+ox),(int)(160*scale+oy)),"Éditeur");}}
   }
   // A blur at the destination must also survive a lens drawn on top of it.
   lens.X=lens.SX=112;lens.Y=lens.SY=112;lens.InPlace=true;foreach(bool before in new[]{true,false}){marks.Clear();if(before)marks.Add(blur);marks.Add(lens);if(!before)marks.Add(blur);using(var image=(Bitmap)Call(s,"Render")){MustStayBlurred(image,new Point(112,112),"Zone floutée sous la loupe");if(Math.Abs(image.GetPixel(112,112).R-128)>3)throw new Exception("Pixels de protection remplacés");}}
   typeof(Studio).GetField("blurAmount",flags).SetValue(s,8);lens.InPlace=false;lens.X=352;lens.Y=160;marks.Clear();marks.Add(blur);marks.Add(lens);using(var image=(Bitmap)Call(s,"Render"))MustStayBlurred(image,new Point(352,160),"Flou local avec flou d’arrière-plan");typeof(Studio).GetField("blurAmount",flags).SetValue(s,0);
   // Solid masks protect the source too, with either drawing order.
   lens.InPlace=false;lens.X=352;lens.Y=160;var mask=new Mark(){Kind="Masquer",X=64,Y=64,BX=160,BY=160,Color=Color.DarkGreen.ToArgb()};foreach(bool before in new[]{true,false}){marks.Clear();if(before)marks.Add(mask);marks.Add(lens);if(!before)marks.Add(mask);using(var image=(Bitmap)Call(s,"Render")){var pixel=image.GetPixel(352,160);if(pixel.G<80||pixel.R>10||pixel.B>10)throw new Exception("Masque absent de la source de loupe");}}
  }
  Console.WriteLine("PASS: le flou local reste flouté dans la loupe, le rendu éditeur, le PNG et les deux formats de presse-papiers, indépendamment de l’ordre des annotations. Presse-papiers système inchangé.");
 }
}
