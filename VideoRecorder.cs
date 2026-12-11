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
 void OpenVideo(){var host=CaptureHost;if(host.videoDialog!=null&&!host.videoDialog.IsDisposed){if(!host.ShowToolDocument(host.videoDialog,"Vidéo")){host.videoDialog.Show();host.videoDialog.Activate();}return;}host.videoDialog=new VideoRecorderDialog(Icon);if(!host.ShowToolDocument(host.videoDialog,"Vidéo"))host.videoDialog.Show(host);}
}
public class VideoRecorderDialog:Form {
 RecordingController controller;Form recordingHost;FormWindowState previousHostState;
 readonly ComboBox mode=new StudioComboBox(),windows=new StudioComboBox();readonly CheckBox nativeCursor=new CheckBox(){Text="Conserver le curseur Windows (main, texte…)",AutoSize=true};readonly CheckBox cursor=new CheckBox(),halo=new CheckBox(),clicks=new CheckBox();readonly NumericUpDown size=new NumericUpDown();readonly Button start=new StudioButton(),pause=new StudioButton(),stop=new StudioButton(),refresh=new StudioButton(),choose=new StudioButton();readonly Label info=new Label();readonly System.Windows.Forms.Timer display=new System.Windows.Forms.Timer(){Interval=200};
 PictureBox sourcePreview;Label sourceSummary,sourceBehaviour;TabControl sections;bool preparing;
 readonly List<CaptureWindow> available=new List<CaptureWindow>();VideoTarget target;TutorialPointer pointer;Task recording;volatile bool paused,ending;volatile string state="";long duration;bool counting;string destination;bool pauseHotkey,stopHotkey;
 [DllImport("user32.dll",SetLastError=true)]static extern bool RegisterHotKey(IntPtr handle,int id,uint modifiers,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr handle,int id);
 public VideoRecorderDialog(Icon icon){
  Text="Vidéo tuto — Capture Studio";Icon=icon;Size=new Size(700,740);MinimumSize=new Size(650,700);StartPosition=FormStartPosition.CenterParent;Font=new Font("Segoe UI",10);BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var shell=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(16)};shell.RowStyles.Add(new RowStyle(SizeType.Absolute,48));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,160));Controls.Add(shell);
  shell.Controls.Add(new Label(){Text="Préparez votre tuto",Dock=DockStyle.Fill,Font=new Font("Segoe UI",16,FontStyle.Bold)},0,0);
  sections=new DocumentTabs(){ItemSize=new Size(220,34)};shell.Controls.Add(sections,0,1);
  var sourceTab=new TabPage("1 · Capture"){BackColor=StudioTheme.Background,ForeColor=StudioTheme.Text};var pointerTab=new TabPage("2 · Pointeur"){BackColor=StudioTheme.Background,ForeColor=StudioTheme.Text};sections.TabPages.Add(sourceTab);sections.TabPages.Add(pointerTab);sections.DrawMode=TabDrawMode.OwnerDrawFixed;sections.DrawItem+=delegate(object sender,DrawItemEventArgs e){using(var brush=new SolidBrush(e.Index==sections.SelectedIndex?StudioTheme.Surface:StudioTheme.Background))e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,sections.TabPages[e.Index].Text,Font,e.Bounds,StudioTheme.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
  var sourcePanel=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14),AutoScroll=true};sourceTab.Controls.Add(sourcePanel);
  sourcePanel.Controls.Add(new Label(){Text="Que voulez-vous filmer ?",Width=560,Height=26});mode.DropDownStyle=ComboBoxStyle.DropDownList;mode.Width=560;mode.Items.AddRange(new object[]{"Une partie d’une fenêtre (sans les barres)","Une fenêtre entière","Une zone fixe de l’écran"});mode.SelectedIndex=0;sourcePanel.Controls.Add(mode);
  windows.DropDownStyle=ComboBoxStyle.DropDownList;windows.Width=560;sourcePanel.Controls.Add(windows);
  var sourceButtons=new FlowLayoutPanel(){Width=570,Height=42};sourcePanel.Controls.Add(sourceButtons);refresh.Text="Actualiser";refresh.Size=new Size(130,34);sourceButtons.Controls.Add(refresh);refresh.Click+=delegate{Reload();};choose.Text="Choisir le cadrage…";choose.Size=new Size(230,34);sourceButtons.Controls.Add(choose);choose.Click+=async delegate{await SelectRegion();};
  sourceSummary=new Label(){Text="Choisissez une fenêtre, puis tracez la partie à conserver. Pour Chrome, excluez les onglets, l’adresse et les favoris.",AutoSize=true,MaximumSize=new Size(560,0),ForeColor=StudioTheme.Secondary};sourcePanel.Controls.Add(sourceSummary);
  sourcePreview=new PictureBox(){Width=560,Height=140,SizeMode=PictureBoxSizeMode.Zoom,BackColor=StudioTheme.Canvas};sourcePanel.Controls.Add(sourcePreview);sourcePreview.Paint+=delegate(object sender,PaintEventArgs e){if(sourcePreview.Image==null)TextRenderer.DrawText(e.Graphics,"L’aperçu de votre cadrage apparaîtra ici",Font,sourcePreview.ClientRectangle,StudioTheme.Secondary,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
  sourceBehaviour=new Label(){AutoSize=true,MaximumSize=new Size(560,0),ForeColor=StudioTheme.Secondary};sourcePanel.Controls.Add(sourceBehaviour);
  mode.SelectedIndexChanged+=delegate{ClearSource();choose.Visible=mode.SelectedIndex!=1;windows.Visible=refresh.Visible=mode.SelectedIndex!=2;choose.Text=mode.SelectedIndex==2?"Choisir la zone…":"Choisir le cadrage…";Reload();};windows.SelectedIndexChanged+=delegate{ClearSource();};
  var pointerPanel=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(14),AutoScroll=true};pointerTab.Controls.Add(pointerPanel);
  pointerPanel.Controls.Add(new Label(){Text="Un repère visible dans la vidéo",Width=560,Height=36,Font=new Font(Font,FontStyle.Bold)});
  cursor.Text="Afficher le pointeur de tuto";halo.Text="Halo autour du pointeur";clicks.Text="Animation des clics";foreach(var box in new[]{cursor,halo,clicks}){box.Checked=true;box.AutoSize=true;box.Margin=new Padding(3,7,3,7);pointerPanel.Controls.Add(box);}pointerPanel.Controls.Add(nativeCursor);
  pointerPanel.Controls.Add(new Label(){Text="Taille du repère (pixels)",Width=560,Height=30,Padding=new Padding(0,8,0,0)});size.Minimum=24;size.Maximum=120;size.Value=56;size.Width=110;pointerPanel.Controls.Add(size);
  var demo=new PointerDemo(){Width=560,Height=100};pointerPanel.Controls.Add(demo);size.ValueChanged+=delegate{demo.MarkerSize=(int)size.Value;demo.Invalidate();};
  var footer=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=3};footer.RowStyles.Add(new RowStyle(SizeType.Absolute,44));footer.RowStyles.Add(new RowStyle(SizeType.Absolute,64));footer.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.Controls.Add(footer,0,2);
  var buttons=new FlowLayoutPanel(){Dock=DockStyle.Fill};footer.Controls.Add(buttons,0,0);start.Text="Enregistrer (3 s)";pause.Text="Pause";stop.Text="Arrêter et enregistrer";foreach(var button in new[]{start,pause,stop}){button.Size=new Size(190,36);buttons.Controls.Add(button);}pause.Enabled=stop.Enabled=false;start.Click+=async delegate{await StartRecording();};pause.Click+=delegate{TogglePause();};stop.Click+=delegate{StopRecording();};
  info.Dock=DockStyle.Fill;info.Text="MP4 sans son · 10 min maximum\nGardez la fenêtre filmée visible au premier plan.";footer.Controls.Add(info,0,1);
  footer.Controls.Add(new Label(){Text="Ctrl+Maj+F9 : pause/reprise   ·   Ctrl+Maj+F10 : arrêter",Dock=DockStyle.Fill,ForeColor=StudioTheme.Secondary},0,2);
  display.Tick+=delegate{if(recording!=null){info.Text=state+"\nDurée : "+TimeSpan.FromTicks(Interlocked.Read(ref duration)).ToString(@"mm\:ss");pause.Text=paused?"Reprendre":"Pause";if(controller!=null&&!controller.IsDisposed)controller.UpdateState(paused,Interlocked.Read(ref duration));}};display.Start();
  FormClosing+=delegate(object sender,FormClosingEventArgs e){if(preparing){e.Cancel=true;return;}if(counting||recording!=null){e.Cancel=true;StopRecording();info.Text="Finalisation du MP4…";}};
  FormClosed+=delegate{display.Dispose();ReleaseInput();if(sourcePreview.Image!=null)sourcePreview.Image.Dispose();};StyleControls(shell);start.BackColor=StudioTheme.Surface;start.ForeColor=StudioTheme.Text;Reload();
 }
 void UpdateStart(){start.Enabled=!preparing&&!counting&&recording==null&&(mode.SelectedIndex==1?windows.SelectedIndex>=0:target!=null);((StudioButton)start).Primary=start.Enabled;if(!preparing&&!counting&&recording==null){string next=start.Enabled?"Prêt à enregistrer. Gardez la source visible.":mode.SelectedIndex==1?"Sélectionnez une fenêtre pour pouvoir enregistrer.":mode.SelectedIndex==2?"Cliquez sur Choisir la zone, puis confirmez le cadre.":"Choisissez une fenêtre puis confirmez le cadrage.";info.Text=next+"\nMP4 sans son · 10 min maximum";}}
 void ClearSource(){target=null;if(sourceBehaviour!=null)sourceBehaviour.Text=mode.SelectedIndex==2?"La zone reste fixe sur l’écran ; elle ne suit pas les déplacements d’une fenêtre.":mode.SelectedIndex==1?"La fenêtre doit rester visible au premier plan. Si sa taille change, l’enregistrement se met en attente.":"Le cadre suit les déplacements de la fenêtre. Si sa taille change, arrêtez puis refaites le cadrage.";if(sourcePreview!=null){var old=sourcePreview.Image;sourcePreview.Image=null;if(old!=null)old.Dispose();}if(sourceSummary!=null)sourceSummary.Text=mode.SelectedIndex==1?"La fenêtre entière sera enregistrée, avec ses barres.":mode.SelectedIndex==2?"La zone reste fixée à l’écran. Tracez uniquement ce que vous voulez filmer.":"Choisissez une fenêtre puis tracez la partie à conserver, sans les barres.";UpdateStart();}
 static void StyleControls(Control root){foreach(Control control in root.Controls){var button=control as Button;if(button!=null){button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=StudioTheme.Track;button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;}var combo=control as ComboBox;if(combo!=null){combo.FlatStyle=FlatStyle.Flat;combo.BackColor=StudioTheme.Surface;combo.ForeColor=StudioTheme.Text;}var number=control as NumericUpDown;if(number!=null){number.BackColor=StudioTheme.Surface;number.ForeColor=StudioTheme.Text;}StyleControls(control);}}
 void Reload(){ClearSource();available.Clear();windows.Items.Clear();if(mode.SelectedIndex==2)return;foreach(var window in WindowCapture.List(Handle)){if(window.Handle==Handle||window.Title.StartsWith("Capture Studio "))continue;available.Add(window);windows.Items.Add(window.Title);}if(windows.Items.Count>0)windows.SelectedIndex=0;}
 async Task SelectRegion(){
  if(preparing||recording!=null)return;preparing=true;SetEditing(false);var preparationHost=TopLevel?this:TopLevelControl as Form;
  try{if(mode.SelectedIndex==0){
    if(windows.SelectedIndex<0||windows.SelectedIndex>=available.Count)throw new InvalidOperationException("Sélectionnez d’abord une fenêtre.");var window=available[windows.SelectedIndex];if(preparationHost!=null)preparationHost.Hide();WindowCapture.SetForegroundWindow(window.Handle);await Task.Delay(350);var validation=new VideoTarget(){Window=window.Handle};var bounds=validation.Resolve();
    using(var image=CaptureFrame(bounds)){if(validation.Resolve()!=bounds)throw new InvalidOperationException("La fenêtre a changé. Recommencez le cadrage.");if(preparationHost!=null)preparationHost.Show();using(var picker=new VideoWindowCropDialog(image,Icon,VideoCropMemory.Recall(window.Handle,image.Size))){if(picker.ShowDialog(this)!=DialogResult.OK)return;var crop=picker.Selection;if(WindowCapture.BoundsFor(window.Handle).Size!=bounds.Size)throw new InvalidOperationException("La fenêtre a changé de taille : recommencez le cadrage.");
      var next=new VideoTarget(){Window=window.Handle,WindowCrop=crop,ReferenceSize=bounds.Size};var preview=image.Clone(crop,PixelFormat.Format32bppRgb);var old=sourcePreview.Image;sourcePreview.Image=preview;if(old!=null)old.Dispose();target=next;VideoCropMemory.Remember(window.Handle,crop);choose.Text="Modifier le cadrage…";sourceSummary.Text="Cadre confirmé : "+crop.Width+" × "+crop.Height+" pixels. Il suit les déplacements de la fenêtre.";}}
   }else{if(preparationHost!=null)preparationHost.Hide();await Task.Delay(200);var bounds=SystemInformation.VirtualScreen;using(var screenshot=CaptureFrame(bounds))using(var picker=new VideoWindowCropDialog(screenshot,Icon,VideoCropMemory.Recall(IntPtr.Zero,screenshot.Size))){if(picker.ShowDialog()==DialogResult.OK){var r=picker.Selection;VideoCropMemory.Remember(IntPtr.Zero,r);var preview=screenshot.Clone(r,PixelFormat.Format32bppRgb);r.Offset(bounds.Location);target=new VideoTarget(){Region=r,FixedRegion=true};choose.Text="Modifier la zone…";var old=sourcePreview.Image;sourcePreview.Image=preview;if(old!=null)old.Dispose();sourceSummary.Text="Zone fixe : "+r.Width+" × "+r.Height+" pixels.";}}}
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Choisir le cadrage");}finally{if(preparationHost!=null)preparationHost.Show();preparing=false;SetEditing(true);}
 }
 async Task StartRecording(){
  if(recording!=null||counting)return;
  try{
   if(mode.SelectedIndex==1){if(windows.SelectedIndex<0)throw new InvalidOperationException("Sélectionnez une fenêtre.");target=new VideoTarget(){Window=available[windows.SelectedIndex].Handle};}if(target==null){sections.SelectedIndex=0;throw new InvalidOperationException("Choisissez et confirmez d’abord le cadrage à filmer.");}if(!target.WindowCrop.IsEmpty)VideoTarget.CropBounds(WindowCapture.BoundsFor(target.Window),target.WindowCrop,target.ReferenceSize);
   using(var dialog=new SaveFileDialog(){Filter="Vidéo MP4|*.mp4",DefaultExt="mp4",FileName="Tuto-"+DateTime.Now.ToString("yyyy-MM-dd-HHmmss")+".mp4",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)}){if(dialog.ShowDialog(this)!=DialogResult.OK)return;destination=dialog.FileName;}
   pauseHotkey=RegisterHotKey(Handle,8201,0x4006,(uint)Keys.F9);stopHotkey=RegisterHotKey(Handle,8202,0x4006,(uint)Keys.F10);if(!pauseHotkey||!stopHotkey)throw new InvalidOperationException("Les raccourcis vidéo sont déjà utilisés. Libérez Ctrl+Maj+F9 et Ctrl+Maj+F10, puis réessayez.");
   ending=paused=false;duration=0;counting=true;SetEditing(false);stop.Enabled=true;pointer=new TutorialPointer();bool showCursor=cursor.Checked,showHalo=halo.Checked,showClicks=clicks.Checked,useNative=nativeCursor.Checked;int marker=(int)size.Value;
   if(target.Window!=IntPtr.Zero)WindowCapture.SetForegroundWindow(target.Window);
   for(int n=3;n>0&&!ending;n--){info.Text="Début dans "+n+"… Remettez la fenêtre à filmer au premier plan.";await Task.Delay(1000);}counting=false;if(ending){ReleaseInput();SetEditing(true);return;}
   EnterRecordingView();state="Préparation de la vidéo…";pause.Enabled=true;
   recording=Task.Run(()=>Record(target,destination,showCursor,showHalo,showClicks,marker,useNative));
   try{await recording;ExitRecordingView();info.Text="MP4 enregistré :\n"+destination;MessageBox.Show(this,"Votre vidéo est enregistrée. Vérifiez le cadrage et les informations visibles avant de la partager.","Vidéo terminée");}
   finally{recording=null;ReleaseInput();SetEditing(true);ExitRecordingView();}
  }catch(Exception ex){counting=false;ReleaseInput();SetEditing(true);ExitRecordingView();MessageBox.Show(this,ex.Message,"Enregistrement vidéo");}
 }
 void EnterRecordingView(){
  recordingHost=TopLevel?this:TopLevelControl as Form;if(recordingHost!=null){previousHostState=recordingHost.WindowState;recordingHost.WindowState=FormWindowState.Minimized;}
  Rectangle source=target.FixedRegion?target.Region:WindowCapture.BoundsFor(target.Window);Screen chosen=null;foreach(var screen in Screen.AllScreens)if(!screen.Bounds.IntersectsWith(source)){chosen=screen;break;}if(chosen==null)chosen=Screen.FromRectangle(source);
  controller=new RecordingController(Icon,TogglePause,StopRecording);controller.Location=new Point(chosen.WorkingArea.Left+12,chosen.WorkingArea.Top+8);if(controller.Bounds.IntersectsWith(source))controller.WindowState=FormWindowState.Minimized;controller.Show();
 }
 void ExitRecordingView(){if(controller!=null){controller.Complete();controller.Dispose();controller=null;}if(recordingHost!=null&&!recordingHost.IsDisposed){recordingHost.WindowState=previousHostState;recordingHost.Show();if(recordingHost is Studio)((Studio)recordingHost).ActivateDocument(this);else recordingHost.Activate();recordingHost=null;}if(TopLevel)WindowState=FormWindowState.Normal;}
 void SetEditing(bool value){sections.Enabled=value;start.Enabled=mode.Enabled=windows.Enabled=refresh.Enabled=choose.Enabled=cursor.Enabled=halo.Enabled=clicks.Enabled=nativeCursor.Enabled=size.Enabled=value;if(value){pause.Enabled=stop.Enabled=false;UpdateStart();}}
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
