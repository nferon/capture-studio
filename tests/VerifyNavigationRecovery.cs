using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Windows.Forms;
public static class VerifyNavigationRecovery {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(object o,string method,params object[] args){return o.GetType().GetMethod(method,flags).Invoke(o,args);}
 static object Get(object o,string field){return o.GetType().GetField(field,flags).GetValue(o);}
 [STAThread]public static void Main(){
  string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-recovery-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  using(var studio=new Studio()){
   typeof(Studio).GetField("suppressRecovery",flags).SetValue(studio,true);Call(studio,"InitializePersistence",folder);Call(studio,"SetPhoto",new Bitmap(2400,1200));Call(studio,"SaveDraft");
   string childDir;
   using(var child=(Studio)Call(studio,"CreateCaptureWindow")){Call(child,"SetPhoto",new Bitmap(80,60));Call(child,"SaveDraft");childDir=(string)Get(child,"dataDirectory");}
   var drafts=(IList)Call(studio,"CollectDraftWindows");if(drafts.Count!=2)throw new Exception("Deux brouillons attendus");
   File.WriteAllText(Path.Combine(childDir,"brouillon.capture"),"interrupted write");File.Copy(Path.Combine(folder,"brouillon.capture"),Path.Combine(childDir,"brouillon.capture.bak"),true);
   if(((IList)Call(studio,"CollectDraftWindows")).Count!=2)throw new Exception("Repli sur sauvegarde absent");
   var canvas=(Control)Get(studio,"canvas");canvas.Size=new Size(800,600);Call(studio,"ZoomAt",2f,new Point(400,300));Call(studio,"PanDown",canvas,new MouseEventArgs(MouseButtons.Middle,1,400,300,0));
   if(!(bool)Get(studio,"panning"))throw new Exception("Pan molette absent");var bitmap=(Bitmap)Get(studio,"panPreview");if(bitmap.Width>2048||bitmap.Height>2048)throw new Exception("Apercu trop grand");Call(studio,"PanMove",canvas,new MouseEventArgs(MouseButtons.Middle,0,460,300,0));Call(studio,"EndPan");Call(studio,"HandleMainShortcuts",new KeyEventArgs(Keys.Space));Call(studio,"PanDown",canvas,new MouseEventArgs(MouseButtons.Left,1,400,300,0));if(!(bool)Get(studio,"panning"))throw new Exception("Pan Espace absent");Call(studio,"EndPan");if(Get(studio,"panPreview")!=null)throw new Exception("Apercu non libere");
  }
  var type=typeof(Studio).Assembly.GetType("CornerSelectionCanvas");using(var image=new Bitmap(600,400))using(var canvas=(Control)Activator.CreateInstance(type,BindingFlags.Instance|BindingFlags.Public,null,new object[]{image},null)){
   canvas.Size=new Size(600,400);var before=(RectangleF)Call(canvas,"Display");Call(canvas,"OnMouseWheel",new MouseEventArgs(MouseButtons.None,0,300,200,120));var after=(RectangleF)Call(canvas,"Display");if(after.Width<=before.Width)throw new Exception("Zoom des coins absent");type.GetMethod("Fit").Invoke(canvas,null);if((RectangleF)Call(canvas,"Display")!=before)throw new Exception("Ajuster ne restaure pas la vue");
  }
  Console.WriteLine("PASS: brouillons multi-fenetres et secours, deplacement molette, apercu limite et libere, zoom et ajustement des coins.");
 }
}
