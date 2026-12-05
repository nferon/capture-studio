using System;using System.Drawing;using System.IO;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;using System.Collections;using System.Collections.Generic;
class VerifyLoupeCenter {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,flags).Invoke(s,args);}
 static object Get(Studio s,string name){return typeof(Studio).GetField(name,flags).GetValue(s);}
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr window);
 static void Centered(Bitmap image,Point expected,string stage){double x=0,y=0;int count=0;for(int py=Math.Max(0,expected.Y-24);py<Math.Min(image.Height,expected.Y+25);py++)for(int px=Math.Max(0,expected.X-24);px<Math.Min(image.Width,expected.X+25);px++){var color=image.GetPixel(px,py);if(color.R>220&&color.B>220&&color.G<50){x+=px;y+=py;count++;}}if(count==0||Math.Abs(x/count-expected.X)>2||Math.Abs(y/count-expected.Y)>2)throw new Exception(stage+" : cible décentrée ou absente ("+(count==0?"absente":(x/count-expected.X).ToString("0.00")+","+(y/count-expected.Y).ToString("0.00"))+")");}
 [STAThread]static void Main(string[] args){
  WindowCapture.EnableDpi();Application.EnableVisualStyles();var seen=new HashSet<uint>();
  foreach(var screen in Screen.AllScreens){using(var studio=new Studio()){
   studio.StartPosition=FormStartPosition.Manual;studio.Bounds=new Rectangle(screen.WorkingArea.X+10,screen.WorkingArea.Y+10,Math.Min(1250,screen.WorkingArea.Width-20),Math.Min(850,screen.WorkingArea.Height-20));
   using(var source=new Bitmap(512,320)){using(var g=Graphics.FromImage(source)){g.Clear(Color.White);g.FillRectangle(Brushes.Cyan,10,10,35,20);g.FillRectangle(Brushes.Magenta,92,76,9,9);}Call(studio,"SetPhoto",new Bitmap(source));}
   studio.ShowInTaskbar=false;studio.Show();Application.DoEvents();uint dpi=GetDpiForWindow(studio.Handle);seen.Add(dpi);var marks=(IList)Get(studio,"marks");var lens=new Mark(){Kind="Loupe",X=300,Y=180,SX=96,SY=80,Size=100,Zoom=2,InPlace=false,Link=false};marks.Add(lens);
   foreach(float zoom in new[]{2f,3.5f,6f})foreach(int shift in new[]{0,35}){
    lens.Zoom=zoom;lens.X=300;lens.Y=180;
    var surface=(Control)Get(studio,"canvas");Call(studio,"UpdateViewport");float currentScale=(float)Get(studio,"scale"),offsetX=(float)Get(studio,"ox"),offsetY=(float)Get(studio,"oy");if(shift!=0){int x=(int)Math.Round(lens.X*currentScale+offsetX),y=(int)Math.Round(lens.Y*currentScale+offsetY);Call(studio,"Down",surface,new MouseEventArgs(MouseButtons.Left,1,x,y,0));Call(studio,"DragMark",surface,new MouseEventArgs(MouseButtons.Left,0,x+(int)Math.Round(shift*currentScale),y,0));typeof(Control).GetMethod("OnMouseUp",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(surface,new object[]{new MouseEventArgs(MouseButtons.Left,1,x+(int)Math.Round(shift*currentScale),y,0)});if(lens.SX!=96||lens.SY!=80||Math.Abs(lens.X-(300+shift))>1)throw new Exception("La cible change lors du glissement du cercle");}
    using(var rendered=(Bitmap)Call(studio,"Render"))using(var stream=new MemoryStream()){rendered.Save(stream,System.Drawing.Imaging.ImageFormat.Png);stream.Position=0;using(var image=new Bitmap(stream)){Centered(image,new Point((int)Math.Round(lens.X),(int)Math.Round(lens.Y)),"PNG, zoom "+zoom);if(image.Size!=new Size(512,320))throw new Exception("Le DPI modifie les dimensions de l’export");}}
    var canvas=(Control)Get(studio,"canvas");foreach(float view in new[]{1f,1.5f}){Call(studio,"ZoomAt",view,new Point(canvas.Width/2,canvas.Height/2));Call(studio,"UpdateViewport");float scale=(float)Get(studio,"scale"),ox=(float)Get(studio,"ox"),oy=(float)Get(studio,"oy");using(var image=new Bitmap(canvas.Width,canvas.Height)){canvas.DrawToBitmap(image,canvas.ClientRectangle);Centered(image,new Point((int)Math.Round(lens.X*scale+ox),(int)Math.Round(lens.Y*scale+oy)),"Éditeur DPI "+dpi+", vue "+view);}}
   }
   typeof(Studio).GetField("crop",flags).SetValue(studio,new Rectangle(20,10,480,300));using(var cropped=(Bitmap)Call(studio,"Render")){if(cropped.Size!=new Size(480,300))throw new Exception("Dimensions du recadrage incorrectes");Centered(cropped,new Point((int)Math.Round(lens.X)-20,(int)Math.Round(lens.Y)-10),"Loupe après recadrage");}
   // Moving an in-place lens intentionally moves its source to the new detail.
   lens.InPlace=true;Call(studio,"TranslateMark",lens,12f,8f);if(lens.SX!=lens.X||lens.SY!=lens.Y)throw new Exception("La loupe sur place ne suit plus sa cible");
   typeof(Studio).GetField("dirty",flags).SetValue(studio,false);studio.Close();
  }}
  bool complete=seen.Contains(96)&&seen.Contains(144);Console.WriteLine("PASS: centrage de mire après déplacement et grossissement, vues 100/150 %, dimensions PNG invariantes. DPI Windows réellement exercés : "+String.Join(", ",seen)+". Matrice Windows 96/144 dpi : "+(complete?"complète":"incomplète, nécessite des écrans configurés à 100 % et 150 %"));
  if(Array.IndexOf(args,"--require-dpi-matrix")>=0&&!complete)throw new Exception("Validation réelle 100 % / 150 % non disponible sur ces écrans.");
 }
}
