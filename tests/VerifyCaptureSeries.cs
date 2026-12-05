using System;using System.Drawing;using System.IO;using System.Linq;using System.Reflection;using System.Windows.Forms;
class VerifyCaptureSeries {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,flags).Invoke(s,args);}
 static Bitmap Image(int w,int h,Color color){var image=new Bitmap(w,h);using(var g=Graphics.FromImage(image))g.Clear(color);return image;}
 [STAThread]static void Main(){
  using(var assembly=new CaptureAssembly()){assembly.Add(Image(80,40,Color.Red));assembly.Add(Image(40,60,Color.Blue));if(assembly.Measure(false,8)!=new Size(80,108))throw new Exception("Dimensions verticales incorrectes");using(var image=assembly.Render(false,8,0)){if(image.GetPixel(10,10).R<240||image.GetPixel(40,70).B<240||image.GetPixel(0,70).R<240||image.GetPixel(0,70).G<240)throw new Exception("Pixels de l’assemblage incorrects");}assembly.Move(1,-1);using(var image=assembly.Render(true,0,0)){if(image.Size!=new Size(120,60)||image.GetPixel(10,10).B<240||image.GetPixel(60,20).R<240)throw new Exception("Ordre horizontal incorrect");}assembly.Remove(0);if(assembly.Count!=1||assembly.Measure(false,0)!=new Size(80,40))throw new Exception("Retrait incorrect");}
  using(var assembly=new CaptureAssembly()){assembly.Add(Image(20000,1,Color.Red));assembly.Add(Image(20000,1,Color.Blue));try{assembly.Measure(true,0);throw new Exception("Dimensions excessives acceptées");}catch(InvalidOperationException){}if(assembly.Count!=2)throw new Exception("Sources perdues après dépassement");}
  using(var studio=new Studio()){
   Call(studio,"SetPhoto",Image(20,20,Color.Green));typeof(Studio).GetField("dirty",flags).SetValue(studio,false);
   Bitmap result=null;using(var series=new CaptureSeriesDialog(null,delegate(int mode,int seconds){},delegate(Bitmap image){result=image;})){
    typeof(Studio).GetField("captureSeries",flags).SetValue(studio,series);series.ResumeSeries();Call(studio,"AcceptCapture",Image(120,90,Color.Red),false);Call(studio,"AcceptCapture",Image(90,120,Color.Blue),false);if(series.CaptureCount!=2||((Bitmap)typeof(Studio).GetField("photo",flags).GetValue(studio)).Width!=20)throw new Exception("La série remplace le projet courant");
    series.BeginCapture();series.CaptureFinished();if(series.CaptureCount!=2)throw new Exception("Annulation perd la série");series.ShowInTaskbar=false;series.Show();Application.DoEvents();using(var preview=new Bitmap(series.Width,series.Height)){series.DrawToBitmap(preview,new Rectangle(Point.Empty,series.Size));preview.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-serie-captures.png"));}
    typeof(CaptureSeriesDialog).GetMethod("MoveSelected",flags).Invoke(series,new object[]{-1});typeof(CaptureSeriesDialog).GetMethod("Assemble",flags).Invoke(series,null);if(result==null||result.Width!=120||result.Height!=218)throw new Exception("Image finale incorrecte");result.Dispose();if(!series.IsDisposed)throw new Exception("Série non terminée");
   }
  }
  Console.WriteLine("PASS: assemblage vertical/horizontal, pixels et marges, réorganisation et retrait, limite sans perte, captures successives sans remplacer l’original, retour après annulation, création finale et aperçu synthétique.");
 }
}
