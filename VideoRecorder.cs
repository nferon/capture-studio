using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;

public partial class Studio {
 VideoRecorderDialog videoDialog;
 bool VideoBusy {get{return CaptureHost.videoDialog!=null&&!CaptureHost.videoDialog.IsDisposed;}}
 void OpenVideo(){var host=CaptureHost;if(host.videoDialog!=null&&!host.videoDialog.IsDisposed){host.videoDialog.Show();host.videoDialog.Activate();return;}host.videoDialog=new VideoRecorderDialog(Icon);host.videoDialog.Show(host);}
}
public class VideoRecorderDialog:Form {
 readonly ComboBox mode=new ComboBox(),windows=new ComboBox();readonly CheckBox nativeCursor=new CheckBox(){Text="Conserver le curseur Windows (main, texte…)",AutoSize=true};readonly CheckBox cursor=new CheckBox(),halo=new CheckBox(),clicks=new CheckBox();readonly NumericUpDown size=new NumericUpDown();readonly Button start=new Button(),pause=new Button(),stop=new Button(),refresh=new Button(),choose=new Button();readonly Label info=new Label();readonly System.Windows.Forms.Timer display=new System.Windows.Forms.Timer(){Interval=200};
 readonly List<CaptureWindow> available=new List<CaptureWindow>();VideoTarget target;TutorialPointer pointer;Task recording;volatile bool paused,ending;volatile string state="";long duration;bool counting;string destination;bool pauseHotkey,stopHotkey;
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr handle,int id,uint modifiers,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr handle,int id);
 public VideoRecorderDialog(Icon icon){
  Text="Vidéo tuto — Capture Studio (essai)";Icon=icon;Size=new Size(640,740);MinimumSize=new Size(600,680);StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var panel=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(18)};Controls.Add(panel);
  panel.Controls.Add(new Label(){Text="Un petit tuto, avec un pointeur bien visible",Width=540,Height=42,Font=new Font(Font,FontStyle.Bold)});
  panel.Controls.Add(new Label(){Text="SOURCE À ENREGISTRER",Width=530,Height=24});mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.Width=530;mode.Items.AddRange(new object[]{"Contenu de Chrome — sans les barres","Fenêtre visible","Zone manuelle"});mode.SelectedIndex=0;panel.Controls.Add(mode);windows.DropDownStyle=ComboBoxStyle.DropDownList;windows.Width=530;panel.Controls.Add(windows);
  refresh.Text="Actualiser les fenêtres";refresh.Size=new Size(240,34);panel.Controls.Add(refresh);refresh.Click+=delegate{Reload();};choose.Text="Sélectionner la zone…";choose.Size=new Size(240,34);choose.Visible=false;panel.Controls.Add(choose);choose.Click+=delegate{SelectRegion();};mode.SelectedIndexChanged+=delegate{target=null;choose.Visible=mode.SelectedIndex==2;windows.Visible=refresh.Visible=mode.SelectedIndex!=2;Reload();};
  panel.Controls.Add(new Label(){Text="INDICATEUR DE SOURIS",Width=530,Height=30,Padding=new Padding(0,8,0,0)});
  cursor.Text="Afficher le pointeur de tuto";halo.Text="Halo violet autour du pointeur";clicks.Text="Animer les clics (gauche et droit)";foreach(var box in new[]{cursor,halo,clicks}){box.Checked=true;box.AutoSize=true;panel.Controls.Add(box);}
  panel.Controls.Add(nativeCursor);
  panel.Controls.Add(new Label(){Text="Taille du repère (pixels)",Width=530,Height=24});size.Minimum=24;size.Maximum=120;size.Value=56;size.Width=110;panel.Controls.Add(size);
  var demo=new PointerDemo(){Width=530,Height=74};panel.Controls.Add(demo);size.ValueChanged+=delegate{demo.MarkerSize=(int)size.Value;demo.Invalidate();};
  var buttons=new FlowLayoutPanel(){Width=540,Height=44};panel.Controls.Add(buttons);start.Text="Enregistrer (3 s)";pause.Text="Pause";stop.Text="Arrêter et sauver";foreach(var button in new[]{start,pause,stop}){button.Size=new Size(165,36);buttons.Controls.Add(button);}pause.Enabled=stop.Enabled=false;start.Click+=async delegate{await StartRecording();};pause.Click+=delegate{TogglePause();};stop.Click+=delegate{StopRecording();};
  info.Width=530;info.Height=90;info.Text="MP4 local • 20 images/s maximum • sans son • limite : 10 min.\nLa fenêtre doit rester visible au premier plan. Une autre fenêtre peut masquer la page : vérifiez votre vidéo avant de la partager.";panel.Controls.Add(info);
  panel.Controls.Add(new Label(){Text="Pendant l’enregistrement : Ctrl+Maj+F9 pause/reprise ; Ctrl+Maj+F10 arrêt. Les clics sont observés uniquement pendant l’enregistrement, sans historique ni envoi.",Width=530,Height=70,ForeColor=StudioTheme.Secondary});
  display.Tick+=delegate{if(recording!=null){info.Text=state+"\nDurée enregistrée : "+TimeSpan.FromTicks(Interlocked.Read(ref duration)).ToString(@"mm\:ss")+" • Ctrl+Maj+F10 : arrêter";pause.Text=paused?"Reprendre":"Pause";}};display.Start();
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(counting||recording!=null){e.Cancel=true;StopRecording();info.Text="Finalisation du MP4…";}};FormClosed+=delegate{display.Dispose();ReleaseInput();};StyleControls(panel);start.BackColor=Color.FromArgb(115,87,255);start.ForeColor=Color.White;Reload();
 }
 static void StyleControls(Control root){foreach(Control control in root.Controls){var button=control as Button;if(button!=null){button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=StudioTheme.Track;button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;}var combo=control as ComboBox;if(combo!=null){combo.FlatStyle=FlatStyle.Flat;combo.BackColor=StudioTheme.Surface;combo.ForeColor=StudioTheme.Text;}var number=control as NumericUpDown;if(number!=null){number.BackColor=StudioTheme.Surface;number.ForeColor=StudioTheme.Text;}StyleControls(control);}}
 void Reload(){available.Clear();windows.Items.Clear();if(mode.SelectedIndex==2)return;foreach(var window in WindowCapture.List(Handle)){if(window.Handle==Handle||window.Title.StartsWith("Capture Studio "))continue;if(mode.SelectedIndex==0&&!VideoTarget.IsChrome(window.Handle))continue;available.Add(window);windows.Items.Add(window.Title);}if(windows.Items.Count>0)windows.SelectedIndex=0;}
 void SelectRegion(){Hide();try{var bounds=SystemInformation.VirtualScreen;using(var screenshot=new Bitmap(bounds.Width,bounds.Height)){using(var g=Graphics.FromImage(screenshot))g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size);using(var picker=new RegionPicker(screenshot,bounds,"Tracez uniquement la zone à filmer — Échap : annuler"))if(picker.ShowDialog()==DialogResult.OK){var r=picker.Selection;r.Offset(bounds.Location);target=new VideoTarget(){Region=r,FixedRegion=true};info.Text="Zone choisie : "+r.Width+" × "+r.Height+" pixels.";}}}finally{Show();}}
 async Task StartRecording(){
  if(recording!=null||counting)return;
  try{
   if(mode.SelectedIndex!=2){if(windows.SelectedIndex<0)throw new InvalidOperationException("Sélectionnez une fenêtre, ou utilisez Zone manuelle.");var window=available[windows.SelectedIndex];target=new VideoTarget(){Window=window.Handle,ChromePage=mode.SelectedIndex==0};if(target.ChromePage)VideoTarget.FindChromePage(target.Window);}if(target==null)throw new InvalidOperationException("Sélectionnez d’abord une zone.");
   using(var dialog=new SaveFileDialog(){Filter="Vidéo MP4|*.mp4",DefaultExt="mp4",FileName="Tuto-"+DateTime.Now.ToString("yyyy-MM-dd-HHmmss")+".mp4",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;destination=dialog.FileName;}
   pauseHotkey=RegisterHotKey(Handle,8201,0x4006,(uint)Keys.F9);stopHotkey=RegisterHotKey(Handle,8202,0x4006,(uint)Keys.F10);if(!pauseHotkey||!stopHotkey)throw new InvalidOperationException("Les raccourcis vidéo sont déjà utilisés. Libérez Ctrl+Maj+F9 et Ctrl+Maj+F10, puis réessayez.");
   ending=paused=false;duration=0;counting=true;SetEditing(false);stop.Enabled=true;pointer=new TutorialPointer();bool showCursor=cursor.Checked,showHalo=halo.Checked,showClicks=clicks.Checked,useNative=nativeCursor.Checked;int marker=(int)size.Value;
   if(target.Window!=IntPtr.Zero)WindowCapture.SetForegroundWindow(target.Window);
   for(int n=3;n>0&&!ending;n--){info.Text="Début dans "+n+"… Remettez la fenêtre à filmer au premier plan.";await Task.Delay(1000);}counting=false;if(ending){ReleaseInput();SetEditing(true);return;}
   WindowState=FormWindowState.Minimized;state="Préparation de la vidéo…";pause.Enabled=true;
   recording=Task.Run(()=>Record(target,destination,showCursor,showHalo,showClicks,marker,useNative));
   try{await recording;WindowState=FormWindowState.Normal;info.Text="MP4 enregistré :\n"+destination;MessageBox.Show(this,"Votre vidéo est enregistrée. Vérifiez le cadrage et les informations visibles avant de la partager.","Vidéo terminée");}
   finally{recording=null;ReleaseInput();SetEditing(true);WindowState=FormWindowState.Normal;}
  }catch(Exception ex){counting=false;ReleaseInput();SetEditing(true);WindowState=FormWindowState.Normal;MessageBox.Show(this,ex.Message,"Enregistrement vidéo");}
 }
 void SetEditing(bool value){start.Enabled=mode.Enabled=windows.Enabled=refresh.Enabled=choose.Enabled=cursor.Enabled=halo.Enabled=clicks.Enabled=nativeCursor.Enabled=size.Enabled=value;if(value)pause.Enabled=stop.Enabled=false;}
 void TogglePause(){if(recording!=null)paused=!paused;}
 void StopRecording(){ending=true;state="Finalisation du MP4…";stop.Enabled=pause.Enabled=false;}
 void ReleaseInput(){if(pointer!=null){pointer.Dispose();pointer=null;}if(pauseHotkey)UnregisterHotKey(Handle,8201);if(stopHotkey)UnregisterHotKey(Handle,8202);pauseHotkey=stopHotkey=false;}
 protected override void WndProc(ref Message m){if(m.Msg==0x312){if(m.WParam.ToInt32()==8201){TogglePause();return;}if(m.WParam.ToInt32()==8202){StopRecording();return;}}base.WndProc(ref m);}
 public static Size OutputSize(Size source){float scale=Math.Min(1,1920f/Math.Max(source.Width,source.Height));return new Size(Math.Max(2,(int)(source.Width*scale)/2*2),Math.Max(2,(int)(source.Height*scale)/2*2));}
 protected virtual Bitmap CaptureFrame(Rectangle bounds){var image=new Bitmap(bounds.Width,bounds.Height,PixelFormat.Format32bppRgb);try{using(var g=Graphics.FromImage(image))g.CopyFromScreen(bounds.Location,Point.Empty,bounds.Size);return image;}catch{image.Dispose();throw;}}
 void Record(VideoTarget source,string output,bool showCursor,bool showHalo,bool showClicks,int marker,bool useNative){
  string temp=Path.Combine(Path.GetDirectoryName(output),".capture-studio-"+Guid.NewGuid().ToString("N")+".partial.mp4");Mp4VideoWriter writer=null;Size size=Size.Empty;int frames=0;var watch=Stopwatch.StartNew();long previous=watch.ElapsedTicks;bool success=false;
  try{while(!ending&&Interlocked.Read(ref duration)<TimeSpan.FromMinutes(10).Ticks){if(paused){state="En pause";Thread.Sleep(50);previous=watch.ElapsedTicks;continue;}
    Rectangle bounds;try{bounds=source.Resolve();}catch(InvalidOperationException ex){state=ex.Message;Thread.Sleep(150);previous=watch.ElapsedTicks;continue;}
    if(writer==null){size=OutputSize(bounds.Size);writer=new Mp4VideoWriter(temp,size.Width,size.Height,20);previous=watch.ElapsedTicks;}
    using(var raw=CaptureFrame(bounds))using(var frame=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb)){
     try{if(source.Resolve()!=bounds){previous=watch.ElapsedTicks;continue;}}catch(InvalidOperationException){previous=watch.ElapsedTicks;continue;}
     using(var g=Graphics.FromImage(frame)){g.Clear(Color.Black);float ratio=Math.Min(size.Width/(float)raw.Width,size.Height/(float)raw.Height);var origin=new PointF((size.Width-raw.Width*ratio)/2,(size.Height-raw.Height*ratio)/2);g.DrawImage(raw,origin.X,origin.Y,raw.Width*ratio,raw.Height*ratio);if(pointer!=null)pointer.Paint(g,bounds,ratio,origin,showCursor,showHalo,showClicks,marker,Color.FromArgb(115,87,255),useNative);}
     long now=watch.ElapsedTicks;long elapsed=Math.Max(500000,(long)((now-previous)*10000000.0/Stopwatch.Frequency));previous=now;writer.AddFrame(frame,elapsed);Interlocked.Add(ref duration,elapsed);frames++;state="● Enregistrement — "+source.ToString();
    }Thread.Sleep(50);
   }
   if(writer!=null&&frames>0){writer.Finish();writer.Dispose();writer=null;if(File.Exists(output))File.Replace(temp,output,null);else File.Move(temp,output);success=true;}else throw new InvalidOperationException("Aucune image enregistrée. Vérifiez que la fenêtre choisie est visible au premier plan.");
  }finally{if(writer!=null)writer.Dispose();if(!success&&File.Exists(temp))File.Delete(temp);}
 }
 sealed class PointerDemo:Control {public int MarkerSize=56;public PointerDemo(){DoubleBuffered=true;BackColor=StudioTheme.Canvas;}protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var brush=new SolidBrush(Color.FromArgb(65,115,87,255)))g.FillEllipse(brush,50-MarkerSize/2,36-MarkerSize/2,MarkerSize,MarkerSize);TutorialPointer.DrawClick(g,new PointF(50,36),.2f,MarkerSize,Color.FromArgb(115,87,255));TutorialPointer.DrawTutorialCursor(g,new PointF(50,36),30,Color.FromArgb(115,87,255));TextRenderer.DrawText(g,"Repère de tuto violet + impulsion au clic",Font,new Point(105,28),StudioTheme.Text);}}
}
