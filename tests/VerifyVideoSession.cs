using System;using System.Drawing;using System.IO;using System.Reflection;using System.Threading;using System.Threading.Tasks;using System.Windows.Forms;using System.Runtime.InteropServices;
class SyntheticTarget:VideoTarget {public int Checks;public override Rectangle Resolve(){Checks++;if(Checks<=2)throw new InvalidOperationException("En attente synthétique");return new Rectangle(0,0,640,360);}}
class SyntheticRecorder:VideoRecorderDialog {
 public int Frames;public bool Fail;
 public SyntheticRecorder():base(null){}
 protected override Bitmap CaptureFrame(Rectangle bounds){Frames++;if(Fail&&Frames==3)throw new InvalidOperationException("Interruption synthétique");if(Frames==2){VerifyVideoSession.Set(this,"paused",true);Task.Run(async delegate{await Task.Delay(250);VerifyVideoSession.Set(this,"paused",false);});}if(Frames==6)VerifyVideoSession.Set(this,"ending",true);var b=new Bitmap(640,360,System.Drawing.Imaging.PixelFormat.Format32bppRgb);using(var g=Graphics.FromImage(b)){g.Clear(Color.Navy);g.FillRectangle(Brushes.Red,0,0,640,60);TutorialPointer.DrawTutorialCursor(g,new PointF(200+Frames*10,120),32,Color.MediumPurple);TutorialPointer.DrawClick(g,new PointF(200,120),.2f,56,Color.MediumPurple);}return b;}
}
class MovingTarget:VideoTarget {int checks;public override Rectangle Resolve(){return new Rectangle((checks++%2)*20,0,640,360);}}
public class VerifyVideoSession {
 static BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Instance;
 public static void Set(object value,string name,object data){typeof(VideoRecorderDialog).GetField(name,flags).SetValue(value,data);}
 static object Get(object value,string name){return typeof(VideoRecorderDialog).GetField(name,flags).GetValue(value);}
 static void Record(VideoRecorderDialog dialog,VideoTarget source,string file){try{typeof(VideoRecorderDialog).GetMethod("Record",flags).Invoke(dialog,new object[]{source,file,false,false,false,56,false});}catch(TargetInvocationException ex){throw ex.InnerException;}}
 [STAThread]public static void Main(){
  string dir=AppDomain.CurrentDomain.BaseDirectory,file=Path.Combine(dir,"verification-video-session.mp4");var target=new SyntheticTarget();
  using(var dialog=new SyntheticRecorder()){Record(dialog,target,file);if(dialog.Frames!=6||target.Checks<12)throw new Exception("Source non contrôlée");if(new FileInfo(file).Length<1000)throw new Exception("Vidéo vide");long duration=(long)Get(dialog,"duration");if(duration<2500000||duration>4000000)throw new Exception("Pause ou attente ajoutée à la durée: "+duration);
   var windows=(ComboBox)Get(dialog,"windows");windows.Items.Clear();windows.Items.Add("Chrome — Exemple synthétique");windows.SelectedIndex=0;dialog.ShowInTaskbar=false;dialog.Show();Application.DoEvents();using(var preview=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(preview,new Rectangle(Point.Empty,dialog.Size));preview.Save(Path.Combine(dir,"verification-video-interface.png"));}var tabs=(TabControl)Get(dialog,"sections");tabs.SelectedIndex=1;Application.DoEvents();using(var preview=new Bitmap(dialog.Width,dialog.Height)){dialog.DrawToBitmap(preview,new Rectangle(Point.Empty,dialog.Size));preview.Save(Path.Combine(dir,"verification-video-pointeur.png"));}dialog.Close();
  }
  var theme=typeof(Studio).Assembly.GetType("StudioTheme").GetField("Dark",BindingFlags.Public|BindingFlags.Static);theme.SetValue(null,true);using(var dark=new SyntheticRecorder()){var choices=(ComboBox)Get(dark,"windows");choices.Items.Clear();choices.Items.Add("Exemple synthétique");choices.SelectedIndex=0;dark.ShowInTaskbar=false;dark.Show();Application.DoEvents();using(var preview=new Bitmap(dark.Width,dark.Height)){dark.DrawToBitmap(preview,new Rectangle(Point.Empty,dark.Size));preview.Save(Path.Combine(dir,"verification-video-sombre.png"));}dark.Close();}theme.SetValue(null,false);
  string previous=Path.Combine(dir,"verification-video-original.mp4");File.WriteAllText(previous,"original conservé");using(var dialog=new SyntheticRecorder(){Fail=true}){try{Record(dialog,new SyntheticTarget(),previous);throw new Exception("Échec attendu");}catch(InvalidOperationException){}if(File.ReadAllText(previous)!="original conservé")throw new Exception("Fichier existant modifié");}
  using(var dialog=new SyntheticRecorder()){string changed=Path.Combine(dir,"verification-video-changed.mp4");if(File.Exists(changed))File.Delete(changed);try{Record(dialog,new MovingTarget(),changed);throw new Exception("Source instable acceptée");}catch(InvalidOperationException){}if(File.Exists(changed))throw new Exception("Images enregistrées après changement de cadre");}
  if(Directory.GetFiles(dir,".capture-studio-*.partial.mp4").Length!=0)throw new Exception("Fichier temporaire non retiré");
  var reference=new Size(1000,700);var crop=new Rectangle(10,140,980,540);if(VideoTarget.CropBounds(new Rectangle(-1200,50,1000,700),crop,reference)!=new Rectangle(-1190,190,980,540))throw new Exception("Le cadre ne suit pas la fenêtre");
  try{VideoTarget.CropBounds(new Rectangle(0,0,1200,700),crop,reference);throw new Exception("Redimensionnement accepté");}catch(InvalidOperationException){}
  try{VideoTarget.CropBounds(new Rectangle(0,0,1000,700),new Rectangle(0,0,1100,700),reference);throw new Exception("Débordement accepté");}catch(InvalidOperationException){}
  if(VideoRecorderDialog.OutputSize(new Size(3840,2160))!=new Size(1920,1080))throw new Exception("Limite 1080p incorrecte");
  Console.WriteLine("PASS: MP4 synthétique, pause et attente hors durée, source revérifiée, arrêt propre, fichier existant préservé, temporaires retirés, interface synthétique.");
 }
}
