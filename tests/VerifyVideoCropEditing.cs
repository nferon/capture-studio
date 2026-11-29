using System;using System.Drawing;using System.Reflection;using System.Windows.Forms;using System.IO;
class VerifyVideoCropEditing {
 static Type canvasType=typeof(Studio).Assembly.GetType("VideoCropCanvas"),memory=typeof(Studio).Assembly.GetType("VideoCropMemory");
 static Rectangle Selection(Control c){return (Rectangle)canvasType.GetProperty("Selection").GetValue(c,null);}
 static void Mouse(Control c,string name,Point p){canvasType.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,new object[]{new MouseEventArgs(MouseButtons.Left,1,p.X,p.Y,0)});}
 static Point ScreenPoint(float x,float y){return new Point((int)(12+x),(int)(12+y));}
 static void Drag(Control c,Point a,Point b){Mouse(c,"OnMouseDown",a);Mouse(c,"OnMouseMove",b);Mouse(c,"OnMouseUp",b);}
 static Control Canvas(Bitmap image,Rectangle initial){return (Control)Activator.CreateInstance(canvasType,BindingFlags.Instance|BindingFlags.Public,null,new object[]{image,initial},null);}
 [STAThread]static void Main(){
  using(var image=new Bitmap(800,500)){
   using(var g=Graphics.FromImage(image)){g.Clear(Color.WhiteSmoke);g.FillRectangle(Brushes.SlateGray,0,0,800,90);g.DrawString("BARRES SIMULEES",SystemFonts.DefaultFont,Brushes.White,20,30);g.DrawString("ZONE DE TUTO SYNTHETIQUE",SystemFonts.DefaultFont,Brushes.Navy,220,220);}
   var initial=new Rectangle(100,100,400,250);
   using(var c=Canvas(image,initial)){c.Size=new Size(824,524);Drag(c,ScreenPoint(300,220),ScreenPoint(350,250));if(Selection(c)!=new Rectangle(150,130,400,250))throw new Exception("Déplacement incorrect");Drag(c,ScreenPoint(350,250),ScreenPoint(800,500));if(Selection(c).Right!=800||Selection(c).Bottom!=500)throw new Exception("Déplacement hors image");}
   var handles=new[]{new Point(100,100),new Point(300,100),new Point(500,100),new Point(500,225),new Point(500,350),new Point(300,350),new Point(100,350),new Point(100,225)};
   foreach(var h in handles)using(var c=Canvas(image,initial)){c.Size=new Size(824,524);Drag(c,ScreenPoint(h.X,h.Y),ScreenPoint(h.X+20,h.Y+20));var next=Selection(c);if(next==initial||next.Width<8||next.Height<8||!new Rectangle(0,0,800,500).Contains(next))throw new Exception("Poignée non ajustable");}
   using(var c=Canvas(image,initial)){c.Size=new Size(824,524);Mouse(c,"OnMouseDown",ScreenPoint(700,450));Mouse(c,"OnMouseUp",ScreenPoint(700,450));if(Selection(c)!=initial)throw new Exception("Simple clic efface le cadre");Drag(c,ScreenPoint(600,380),ScreenPoint(780,480));if(Selection(c)!=new Rectangle(600,380,180,100))throw new Exception("Nouveau cadre incorrect");canvasType.GetMethod("OnKeyDown",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(c,new object[]{new KeyEventArgs(Keys.Shift|Keys.Left)});if(Selection(c).X!=590)throw new Exception("Déplacement clavier incorrect");}
   memory.GetMethod("Remember").Invoke(null,new object[]{new IntPtr(123),initial});if((Rectangle)memory.GetMethod("Recall").Invoke(null,new object[]{new IntPtr(123),image.Size})!=initial)throw new Exception("Cadre perdu à la réouverture");var fitted=(Rectangle)memory.GetMethod("Recall").Invoke(null,new object[]{new IntPtr(123),new Size(300,200)});if(fitted!=new Rectangle(0,0,300,200))throw new Exception("Cadre hors nouvelle image");
   var dialogType=typeof(Studio).Assembly.GetType("VideoWindowCropDialog");using(var dialog=(Form)Activator.CreateInstance(dialogType,BindingFlags.Instance|BindingFlags.Public,null,new object[]{image,null,initial},null)){dialog.ShowInTaskbar=false;dialog.Show();Application.DoEvents();if((Rectangle)dialogType.GetProperty("Selection").GetValue(dialog,null)!=initial)throw new Exception("Cadre initial non repris");using(var preview=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(preview,new Rectangle(Point.Empty,dialog.Size));preview.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-video-cadrage.png"));}dialog.Close();}
  }
  Console.WriteLine("PASS: déplacement, limites, huit poignées, clic extérieur préservé, nouveau cadre, clavier, rappel et adaptation du cadre, aperçu synthétique.");
 }
}
