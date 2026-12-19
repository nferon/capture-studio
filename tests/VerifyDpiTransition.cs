using System;using System.Drawing;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;
class VerifyDpiTransition {
 // The CI desktop is only 1024x768. Allow this synthetic window to extend
 // beyond it so WM_DPICHANGED can exercise a constant logical workspace.
 // No desktop pixels are captured; DrawToBitmap renders the fixture itself.
 sealed class Fixture:Studio {
  protected override void WndProc(ref Message message){base.WndProc(ref message);if(message.Msg==0x0024&&message.LParam!=IntPtr.Zero){Marshal.WriteInt32(message.LParam,32,16384);Marshal.WriteInt32(message.LParam,36,16384);}}
 }
 [StructLayout(LayoutKind.Sequential)]struct Rect {public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,IntPtr lparam);
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr handle);
 static BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string n,params object[] a){return typeof(Studio).GetMethod(n,f).Invoke(s,a);}
 static object Get(Studio s,string n){return typeof(Studio).GetField(n,f).GetValue(s);}
 [STAThread]static void Main(){WindowCapture.EnableDpi();Application.EnableVisualStyles();using(var form=new Fixture()){
  Call(form,"EnableDocumentTabs");form.ShowInTaskbar=false;form.Show();Call(form,"SetPhoto",new Bitmap(640,400));Application.DoEvents();uint real=GetDpiForWindow(form.Handle);var seen=new System.Collections.Generic.List<int>();form.DpiChanged+=delegate(object sender,DpiChangedEventArgs e){seen.Add(e.DeviceDpiNew);};
  int previous=(int)real;
  foreach(int dpi in new[]{144,96,(int)real}){
   // Windows proposes a resized outer rectangle that preserves the logical
   // window size. A fixed pixel rectangle instead squeezes a 100% window when
   // asking its children to grow by 150%, which is a different layout scenario.
   var rect=new Rect(){Left=20,Top=20,Right=20+(int)Math.Ceiling(form.Width*dpi/(double)previous),Bottom=20+(int)Math.Ceiling(form.Height*dpi/(double)previous)};IntPtr data=Marshal.AllocHGlobal(Marshal.SizeOf(rect));try{Marshal.StructureToPtr(rect,data,false);SendMessage(form.Handle,0x02E0,new IntPtr(dpi|(dpi<<16)),data);Application.DoEvents();}finally{Marshal.FreeHGlobal(data);}previous=dpi;
   using(var output=(Bitmap)Call(form,"Render"))if(output.Size!=new Size(640,400))throw new Exception("Le changement de DPI altère l’export");var ocr=(Control)Get(form,"clearCaptureAction");if(ocr.Right>ocr.Parent.ClientSize.Width||!ocr.Visible)throw new Exception("Commande OCR coupée après transition DPI : cible="+dpi+", réel="+real+", fenêtre="+form.Size+", OCR="+ocr.Bounds+", parent="+ocr.Parent.ClientSize+", visible="+ocr.Visible+", écran="+Screen.FromHandle(form.Handle).Bounds);using(var view=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(view,new Rectangle(Point.Empty,form.Size));view.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-transition-dpi-"+dpi+".png"));}
  }if(!seen.Contains(144)||!seen.Contains(96))throw new Exception("Transitions non traitees par Windows Forms");typeof(Studio).GetField("explicitQuit",f).SetValue(form,true);form.Close();Console.WriteLine("PASS: événements Windows Forms WM_DPICHANGED 144/96 dpi simulés, export inchangé et commande OCR accessible. DPI réel du moniteur : "+real+" ; ceci ne valide pas un écran Windows réel à 150 %.");
 }}
}
