using System;using System.Drawing;using System.IO;using System.Reflection;using System.Collections;using System.Windows.Forms;
class VerifyHandNavigation {
 static BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Get(Studio s,string name){return typeof(Studio).GetField(name,f).GetValue(s);}
 static void Set(Studio s,string name,object value){typeof(Studio).GetField(name,f).SetValue(s,value);}
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,f).Invoke(s,args);}
 static void Event(Control control,string name,object args){control.GetType().GetMethod(name,f).Invoke(control,new[]{args});}
 static void Must(bool value,string message){if(!value)throw new Exception(message);}
 static PointF Center(Studio s){return (PointF)Get(s,"viewCenter");}
 static void Start(Studio s,Control canvas){Event(canvas,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,400,300,0));}
 static void Flick(Studio s,Control canvas){Start(s,canvas);double t=(double)Get(s,"panSampleTime");Call(s,"PanTo",new Point(440,300),t+.02);Call(s,"ReleasePan",t+.03);}
 [STAThread]static void Main(){WindowCapture.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  using(var s=new Studio())using(var source=new Bitmap(3000,1800)){
   using(var g=Graphics.FromImage(source))g.Clear(Color.White);Call(s,"SetPhoto",new Bitmap(source));var canvas=(Control)Get(s,"canvas");canvas.Size=new Size(800,600);Call(s,"ZoomAt",2f,new Point(400,300));
   var prefs=(StudioPreferences)Get(s,"preferences");Must(!prefs.PanInertia,"Inertie activée par défaut");Call(s,"HandleMainShortcuts",new KeyEventArgs(Keys.Space));var open=canvas.Cursor;Must(open!=Cursors.Hand&&open!=Cursors.Default,"Main ouverte absente");
   Call(s,"PreparePanPreview");var cache=Get(s,"cachedPanPreview");Start(s,canvas);Must((bool)Get(s,"panning"),"Espace + clic réel non transmis");var closed=canvas.Cursor;Must(closed.Handle!=open.Handle&&closed.HotSpot==open.HotSpot,"Main fermée absente ou point de prise déplacé");Must(Object.ReferenceEquals(cache,Get(s,"panPreview")),"L’aperçu préparé est recalculé au clic");
   var before=Center(s);Event(canvas,"OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,460,320,0));var after=Center(s);Must(Math.Abs(after.X-before.X+30)<.01&&Math.Abs(after.Y-before.Y+10)<.01,"L’image ne suit pas exactement le pointeur");
   Event(canvas,"OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,460,320,0));Must(!(bool)Get(s,"inertiaActive")&&canvas.Cursor.Handle==open.Handle,"Relâchement sans inertie incorrect");
   Start(s,canvas);double t=(double)Get(s,"panSampleTime");Call(s,"PanTo",new Point(10000,300),t+.02);float edge=Center(s).X;Call(s,"PanTo",new Point(9990,300),t+.04);Must(Center(s).X>edge,"Accrochage au bord au changement de direction");Call(s,"EndPan");
   Call(s,"ZoomAt",2f,new Point(400,300));Set(s,"viewCenter",new PointF(1500,900));Call(s,"UpdateViewport");prefs.PanInertia=true;Flick(s,canvas);Must((bool)Get(s,"inertiaActive"),"Glissement rapide sans inertie");before=Center(s);Call(s,"AdvanceInertia",.016);float first=before.X-Center(s).X;before=Center(s);Call(s,"AdvanceInertia",.016);float second=before.X-Center(s).X;Must(first>second&&second>0,"Inertie sans ralentissement");
   Event(s,"OnKeyUp",new KeyEventArgs(Keys.Space));int count=((IList)Get(s,"marks")).Count;((ComboBox)Get(s,"tool")).SelectedIndex=3;Event(canvas,"OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,450,300,0));Must(!(bool)Get(s,"inertiaActive")&&((IList)Get(s,"marks")).Count==count,"Le clic d’arrêt crée une annotation ou n’arrête pas le mouvement");Call(s,"HandleMainShortcuts",new KeyEventArgs(Keys.Space));Call(s,"EndPan");
   Flick(s,canvas);for(int i=0;i<100;i++)Call(s,"AdvanceInertia",.016);Must(!(bool)Get(s,"inertiaActive"),"Inertie interminable");
   Start(s,canvas);t=(double)Get(s,"panSampleTime");Call(s,"PanTo",new Point(450,300),t+.02);Call(s,"ReleasePan",t+.25);Must(!(bool)Get(s,"inertiaActive"),"Fausse inertie après une pause");
   Set(s,"viewCenter",new PointF(1500,900));Call(s,"UpdateViewport");Flick(s,canvas);Event(s,"OnDeactivate",EventArgs.Empty);Must(!(bool)Get(s,"inertiaActive")&&!(bool)Get(s,"spaceHeld"),"Perte de focus sans arrêt");
   Event(canvas,"OnMouseDown",new MouseEventArgs(MouseButtons.Middle,1,400,300,0));t=(double)Get(s,"panSampleTime");Call(s,"PanTo",new Point(440,300),t+.02);Call(s,"ReleasePan",t+.03);Must((bool)Get(s,"inertiaActive"),"Inertie du clic molette absente");Call(s,"ZoomAt",2f,new Point(400,300));Must(!(bool)Get(s,"inertiaActive"),"Le zoom n’arrête pas l’inertie");
   Call(s,"HandleMainShortcuts",new KeyEventArgs(Keys.Space));var marks=(IList)Get(s,"marks");marks.Add(new Mark(){Kind="Masquer",X=30,Y=40,BX=130,BY=140,Color=Color.Black.ToArgb()});Must(!(bool)Call(s,"PanPreviewCurrent"),"Ancien aperçu réutilisé après masquage");Start(s,canvas);Must(!Object.ReferenceEquals(cache,Get(s,"panPreview")),"Cache périmé utilisé");var protectedPreview=(Bitmap)Get(s,"panPreview");Must(protectedPreview.GetPixel(80*protectedPreview.Width/3000,90*protectedPreview.Height/1800).R<10,"L’aperçu dévoile le masque");Call(s,"EndPan");
   // Canceling the settings dialog must not change this preference.
   using(var dialog=(Form)Call(s,"CreateSettingsDialog")){var box=dialog.Controls.Find("PanInertia",true);Must(box.Length==1&&((CheckBox)box[0]).Checked,"Option d’inertie introuvable");((CheckBox)box[0]).Checked=false;}Must(prefs.PanInertia,"Annuler a changé l’inertie");
   var json=new System.Web.Script.Serialization.JavaScriptSerializer();Must(!json.Deserialize<StudioPreferences>("{}").PanInertia&&json.Deserialize<StudioPreferences>(json.Serialize(prefs)).PanInertia,"Préférence non compatible avec les anciens réglages ou non conservée");
   var handType=typeof(Studio).Assembly.GetType("PanHandCursors");foreach(int dpi in new[]{96,144})foreach(bool grip in new[]{false,true})using(var bitmap=(Bitmap)handType.GetMethod("Draw").Invoke(null,new object[]{grip,dpi}))bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-main-"+dpi+"-"+(grip?"fermee":"ouverte")+".png"));
  }
  Console.WriteLine("PASS: mains ouverte/fermée, cache réutilisé sans rendu complet au clic, déplacement exact et retour depuis un bord, inertie facultative amortie, arrêt au clic/perte de focus, cache invalidé après masquage, paramètres annulables. Images synthétiques locales.");
 }
}
