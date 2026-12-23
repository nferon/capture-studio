using System;using System.Drawing;using System.Reflection;using System.Runtime.InteropServices;using System.Windows.Forms;
class VerifyDpiTransition {
 // The CI desktop is only 1024x768. Allow this synthetic window to extend
 // beyond it so WM_DPICHANGED can exercise a constant logical workspace.
 // No desktop pixels are captured; DrawToBitmap renders the fixture itself.
 sealed class Fixture:Studio {
  // Form.MinimumSize's native setter also clips to the physical working area.
  // Keep the requested constraint in this virtual desktop fixture. The app's
  // real WndProc and all layout/menu assertions still run; removing its DPI
  // correction must fail this test. This is not a real-monitor validation.
  Size requestedMinimum;
  public override Size MinimumSize{get{return requestedMinimum;}set{base.MinimumSize=value;requestedMinimum=value;}}
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override void WndProc(ref Message message){base.WndProc(ref message);if(message.Msg==0x0024&&message.LParam!=IntPtr.Zero){Marshal.WriteInt32(message.LParam,32,16384);Marshal.WriteInt32(message.LParam,36,16384);}}
 }
 [StructLayout(LayoutKind.Sequential)]struct Rect {public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr handle,int message,IntPtr wparam,IntPtr lparam);
 [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr handle);
 static BindingFlags f=BindingFlags.Instance|BindingFlags.NonPublic;
 static object Call(Studio s,string n,params object[] a){return typeof(Studio).GetMethod(n,f).Invoke(s,a);}
 static object Get(Studio s,string n){return typeof(Studio).GetField(n,f).GetValue(s);}
 static void VerifyOcr(Studio form,int dpi,string scenario){
  var button=(Button)Get(form,"clearCaptureAction");
  for(Control child=button;child.Parent!=null;child=child.Parent){
   var visible=child.Parent.ClientRectangle;
   if(!child.Visible||!visible.Contains(child.Bounds))throw new Exception("Commande OCR coupée ("+scenario+", DPI simulé="+dpi+") : fenêtre="+form.Size+", contrôle="+child.Bounds+", parent="+visible);
  }
  // WM_DPICHANGED is simulated; the real drawing DC keeps the monitor DPI.
  // Project its text measurement to the requested DPI instead of treating the
  // unchanged monitor DC as proof of actual Windows font rendering at 150%.
  int textWidth;using(var graphics=button.CreateGraphics())textWidth=(int)Math.Ceiling(TextRenderer.MeasureText(graphics,button.Text,button.Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine).Width*dpi/(double)graphics.DpiX);
  if(textWidth>button.Width-8)throw new Exception("Libellé OCR tronqué : "+scenario+", DPI="+dpi+", texte="+textWidth+", bouton="+button.Width+", police="+button.Font);
  // Exercise the same button as the user, without launching OCR on the screen.
  var menu=(ContextMenuStrip)Get(form,"ocrMenu");
  // Show() is synchronous. Inspect immediately: this non-activating fixture
  // must not depend on retaining focus over the user's foreground window.
  try{button.PerformClick();if(!menu.Visible||menu.Items.Count!=4)throw new Exception("Le bouton OCR n’ouvre pas ses quatre choix : "+scenario);foreach(ToolStripItem item in menu.Items)if(!item.Available||!item.Enabled)throw new Exception("Choix OCR inaccessible : "+item.Text);}finally{menu.Close();}
  using(var output=(Bitmap)Call(form,"Render"))if(output.Size!=new Size(640,400))throw new Exception("Le changement de DPI altère l’export");
 }
 [STAThread]static void Main(){WindowCapture.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);foreach(string theme in new[]{"Clair","Sombre"})using(var form=new Fixture()){
  ((StudioPreferences)Get(form,"preferences")).Theme=theme;Call(form,"ApplyWindowsTheme");
  Call(form,"EnableDocumentTabs");form.ShowInTaskbar=false;form.Show();Call(form,"SetPhoto",new Bitmap(640,400));Application.DoEvents();uint real=GetDpiForWindow(form.Handle);var seen=new System.Collections.Generic.List<int>();form.DpiChanged+=delegate(object sender,DpiChangedEventArgs e){seen.Add(e.DeviceDpiNew);};
  int previous=(int)real;
  foreach(int dpi in new[]{96,144,96,144,(int)real}){
   // Windows proposes a resized outer rectangle that preserves the logical
   // window size. A fixed pixel rectangle instead squeezes a 100% window when
   // asking its children to grow by 150%, which is a different layout scenario.
   var expectedMinimum=new Size((int)Math.Ceiling(form.MinimumSize.Width*dpi/(double)previous),(int)Math.Ceiling(form.MinimumSize.Height*dpi/(double)previous));
   var rect=new Rect(){Left=20,Top=20,Right=20+(int)Math.Ceiling(form.Width*dpi/(double)previous),Bottom=20+(int)Math.Ceiling(form.Height*dpi/(double)previous)};IntPtr data=Marshal.AllocHGlobal(Marshal.SizeOf(rect));try{Marshal.StructureToPtr(rect,data,false);SendMessage(form.Handle,0x02E0,new IntPtr(dpi|(dpi<<16)),data);Application.DoEvents();}finally{Marshal.FreeHGlobal(data);}previous=dpi;
   if(form.MinimumSize!=expectedMinimum)throw new Exception("La taille minimale ne suit pas le DPI : attendu="+expectedMinimum+", obtenu="+form.MinimumSize);
   VerifyOcr(form,dpi,"transition / "+theme);
   // The narrow supported case is the current DPI-scaled MinimumSize, not
   // 1050 physical pixels at every DPI. Keep it narrow for the next transition.
   Console.WriteLine("DPI="+dpi+", fenêtre="+form.Size+", minimum="+form.MinimumSize);form.Size=form.MinimumSize;Application.DoEvents();VerifyOcr(form,dpi,"largeur minimale / "+theme);
   using(var view=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(view,new Rectangle(Point.Empty,form.Size));view.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"verification-transition-dpi-"+dpi+"-"+theme+"-minimum.png"));}
  }if(!seen.Contains(144)||!seen.Contains(96))throw new Exception("Transitions non traitees par Windows Forms");typeof(Studio).GetField("explicitQuit",f).SetValue(form,true);form.Close();Console.WriteLine("PASS: transitions 96/144 dpi simulées et largeur minimale, thème "+theme+", bouton OCR non coupé et quatre choix ouverts, export inchangé. DPI réel du moniteur : "+real+" ; ceci ne valide pas un écran Windows réel à 150 %.");
 }}
}
