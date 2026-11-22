using System;
using System.Drawing;
using System.Reflection;
using System.Collections;
using System.Windows.Forms;
public static class VerifyDuplicateGesture {
 static BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string name,params object[] args){return typeof(Studio).GetMethod(name,flags).Invoke(s,args);}
 static object Get(Studio s,string name){return typeof(Studio).GetField(name,flags).GetValue(s);}
 [STAThread] public static void Main(){
  using(var s=new Studio()){
   Call(s,"SetPhoto",new Bitmap(800,600));var marks=(IList)Get(s,"marks");var canvas=(Control)Get(s,"canvas");canvas.Size=new Size(800,600);Call(s,"UpdateViewport");
   foreach(string kind in new[]{"Flou local","Texte","Flèche","Loupe","Numéro"}){
    marks.Clear();var original=new Mark(){Kind=kind,X=200,Y=200,BX=300,BY=240,SX=200,SY=200,Size=100,Zoom=3,Width=4,Color=Color.Blue.ToArgb(),Text=kind=="Numéro"?"1":"Exemple",BlurSigma=7,BlurBorder=false,InPlace=kind=="Loupe"};marks.Add(original);
    float scale=(float)Get(s,"scale"),ox=(float)Get(s,"ox"),oy=(float)Get(s,"oy");var start=new Point((int)(200*scale+ox),(int)(200*scale+oy));var point=new PointF(200,200);
    if(!(bool)Call(s,"BeginAltDuplicate",point,start,Keys.Alt))throw new Exception("Element non reconnu: "+kind);
    if(!(bool)Call(s,"ContinueAltDuplicate",new Point(start.X+1,start.Y+1))||marks.Count!=1)throw new Exception("Copie sans glisser");
    var end=new Point(start.X+40,start.Y+30);Call(s,"DragMark",canvas,new MouseEventArgs(MouseButtons.Left,0,end.X,end.Y,0));
    if(marks.Count!=2)throw new Exception("Copie absente: "+kind);var copy=(Mark)marks[1];
    if(ReferenceEquals(copy,original)||original.X!=200||copy.X==original.X||copy.Color!=original.Color||copy.BlurSigma!=7||copy.BlurBorder)throw new Exception("Original ou reglages alteres: "+kind);
    if(kind=="Numéro"&&copy.Text!="2")throw new Exception("Numero suivant absent");if(kind=="Texte"&&copy.Text!="Exemple")throw new Exception("Texte perdu");
    if(kind=="Loupe"&&(copy.SX!=copy.X||copy.SY!=copy.Y))throw new Exception("Cible loupe incorrecte");
    Call(s,"Undo");marks=(IList)Get(s,"marks");if(marks.Count!=1||((Mark)marks[0]).X!=200)throw new Exception("Annulation incorrecte");
    Call(s,"Redo");marks=(IList)Get(s,"marks");if(marks.Count!=2)throw new Exception("Retablissement incorrect");
   }
  }
  Console.WriteLine("PASS: Alt-glisser flou, texte, fleche, loupe et numero suivant ; seuil de geste, original preserve, annuler/retablir.");
 }
}
