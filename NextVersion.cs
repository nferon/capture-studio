using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Win32;

public partial class Studio {
 bool imageSelected,spaceHeld,explicitQuit;MouseButtons panButton;
 bool TextInputFocused(){Control control=ActiveControl;while(control is ContainerControl&&((ContainerControl)control).ActiveControl!=null)control=((ContainerControl)control).ActiveControl;return textTarget!=null||control is TextBoxBase||control is UpDownBase||inlineText.ContainsFocus;}
 bool HandleMainShortcuts(KeyEventArgs e){
  if(e.Control&&!e.Alt&&!e.Shift&&e.KeyCode==Keys.O){FinishInlineText(true);OpenProject();e.SuppressKeyPress=true;return true;}
  if(TryExportShortcut(e.KeyData)){e.SuppressKeyPress=true;return true;}
  if(TextInputFocused())return false;
  if(e.KeyCode==Keys.Space&&!e.Control&&!e.Alt){spaceHeld=true;UpdatePanCursor();SchedulePanPreview();e.SuppressKeyPress=true;return true;}
  if(!e.Control)return false;
  if(e.KeyCode==Keys.A){SelectImage();e.SuppressKeyPress=true;return true;}
  if(e.KeyCode==Keys.C){CopyCompleteImage();e.SuppressKeyPress=true;return true;}
  if(e.KeyCode==Keys.V){PasteImage();e.SuppressKeyPress=true;return true;}return false;
 }
 protected virtual void RunExportShortcut(){FinishInlineText(true);Export();}
 bool TryExportShortcut(Keys keys){
  if(captureHost==null&&documentTabs!=null&&FindDocumentPage(this)!=documentTabs.SelectedTab)return false;
  bool primary=keys==(Keys.Control|Keys.Shift|Keys.S);
  bool alternate=keys==(Keys.Alt|Keys.Shift|Keys.S);
  if(!primary&&!alternate)return false;
  RunExportShortcut();return true;
 }
 protected override bool ProcessCmdKey(ref Message message,Keys keyData){if(keyData==(Keys.Control|Keys.Tab)&&SwitchDocument(1))return true;if(keyData==(Keys.Control|Keys.Shift|Keys.Tab)&&SwitchDocument(-1))return true;if(keyData==(Keys.Control|Keys.Oemcomma)){ShowSettings();return true;}if(keyData==(Keys.Control|Keys.W)){CloseCurrentDocument();return true;}if(keyData==(Keys.Control|Keys.N)){OpenNewWindow(new string[0]);return true;}if(TryExportShortcut(keyData))return true;return base.ProcessCmdKey(ref message,keyData);}
 void SelectImage(){if(photo==null)return;selected=null;selection.Clear();imageSelected=true;RefreshSelection();canvas.Invalidate();status.Text="Image entière sélectionnée • Ctrl+C pour la copier avec ses annotations";}
 DataObject BuildImageClipboard(){if(photo==null)return null;using(var bitmap=Render()){var data=new DataObject();data.SetData(DataFormats.Bitmap,true,new Bitmap(bitmap));using(var png=new MemoryStream()){bitmap.Save(png,System.Drawing.Imaging.ImageFormat.Png);data.SetData("PNG",false,new MemoryStream(png.ToArray()));data.SetData("CanUploadToCloudClipboard",false,new MemoryStream(new byte[4]));}return data;}}
 void WriteImageClipboard(){DataObject data=null;try{data=BuildImageClipboard();if(data!=null)Clipboard.SetDataObject(data,true,5,80);}finally{if(data!=null){foreach(string format in new[]{DataFormats.Bitmap,"PNG","CanUploadToCloudClipboard"}){var value=data.GetData(format) as IDisposable;if(value!=null)value.Dispose();}}}}
 void CopyCompleteImage(){if(photo==null)return;FinishInlineText(true);try{WriteImageClipboard();status.Text="Image copiée avec ses annotations • Ctrl+V dans Discord ou une autre application";}catch(Exception ex){status.Text="Copie indisponible : "+ex.Message;}}
 void DrawImageSelection(Graphics g){if(!imageSelected)return;var r=ViewRect;using(var pen=new Pen(Color.FromArgb(115,87,255),2/scale)){pen.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;g.DrawRectangle(pen,r.Left+1/scale,r.Top+1/scale,r.Width-2/scale,r.Height-2/scale);}}
 void InitializeNextVersion(){
  KeyUp+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Space){spaceHeld=false;if(panning&&panButton==MouseButtons.Left)EndPan();UpdatePanCursor();}};
  Deactivate+=delegate{foreach(var window in CaptureWindows()){window.spaceHeld=false;window.EndPan();}};
 }
 void QuitApplication(){if(captureHost==null&&documentTabs!=null&&videoDialog!=null&&!videoDialog.IsDisposed){videoDialog.Close();if(!videoDialog.IsDisposed)return;}if(VideoBusy){CaptureHost.videoDialog.Show();CaptureHost.videoDialog.Activate();MessageBox.Show(this,"Arrêtez la vidéo puis fermez sa fenêtre avant de quitter.","Vidéo en cours");return;}if(captureHost!=null){Close();return;}if(!CloseSeriesBeforeExit())return;var windows=CaptureWindows();foreach(var window in windows){window.FinishInlineText(true);if(!window.ConfirmDiscard())return;}closingCaptureWindows=true;foreach(var window in windows)if(window!=this){window.explicitQuit=true;window.Close();}explicitQuit=true;Close();if(!IsDisposed)explicitQuit=false;closingCaptureWindows=false;}
 void HandleWindowClosing(FormClosingEventArgs e){
  if(captureHost==null&&documentTabs!=null&&!explicitQuit&&!closingCaptureWindows&&!preferences.CloseToTray&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;BeginInvoke(new Action(QuitApplication));return;}
  if(captureHost==null&&documentTabs==null&&captureSeries!=null&&!captureSeries.IsDisposed){e.Cancel=true;captureSeries.Show();captureSeries.Activate();return;}
  if(captureHost==null&&documentTabs==null&&VideoBusy){e.Cancel=true;CaptureHost.videoDialog.Show();CaptureHost.videoDialog.Activate();return;}
  SaveWindowPlacement();
  if(closingCaptureWindows)return;
  if(captureHost==null&&e.CloseReason==CloseReason.UserClosing&&!explicitQuit&&CaptureWindows().Count>1){FinishInlineText(true);SaveDraft();EnsureTray();Hide();e.Cancel=true;return;}
  if(captureHost!=null){if(e.CloseReason==CloseReason.UserClosing)e.Cancel=!ConfirmDiscard();return;}
  if(e.CloseReason==CloseReason.UserClosing&&!explicitQuit&&preferences.CloseToTray){FinishInlineText(true);SaveDraft();SavePreferences();EnsureTray();Hide();e.Cancel=true;return;}
  if(e.CloseReason==CloseReason.UserClosing)e.Cancel=!ConfirmDiscard();
 }
 void SaveWindowPlacement(){if(!preferences.RememberWindow)return;Rectangle r=WindowState==FormWindowState.Normal?Bounds:RestoreBounds;if(r.Width<1||r.Height<1)return;preferences.WindowX=r.X;preferences.WindowY=r.Y;preferences.WindowW=r.Width;preferences.WindowH=r.Height;preferences.Maximized=WindowState==FormWindowState.Maximized;}
 public static Rectangle VisiblePlacement(Rectangle saved,Rectangle[] areas){
  if(areas==null||areas.Length==0)return saved;Rectangle area=areas.OrderByDescending(a=>{var intersection=Rectangle.Intersect(a,saved);return (long)Math.Max(0,intersection.Width)*Math.Max(0,intersection.Height);}).First();
  int width=Math.Min(area.Width,Math.Max(600,saved.Width)),height=Math.Min(area.Height,Math.Max(400,saved.Height));int x=Math.Max(area.Left,Math.Min(area.Right-width,saved.X)),y=Math.Max(area.Top,Math.Min(area.Bottom-height,saved.Y));return new Rectangle(x,y,width,height);
 }
 void RestoreWindowPlacement(){if(!preferences.RememberWindow||preferences.WindowW<=0)return;var r=VisiblePlacement(new Rectangle(preferences.WindowX,preferences.WindowY,preferences.WindowW,preferences.WindowH),Screen.AllScreens.Select(s=>s.WorkingArea).ToArray());MinimumSize=new Size(Math.Min(MinimumSize.Width,r.Width),Math.Min(MinimumSize.Height,r.Height));StartPosition=FormStartPosition.Manual;Bounds=r;if(preferences.Maximized)WindowState=FormWindowState.Maximized;}
 bool IsStartupEnabled(){using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return key!=null&&key.GetValue("CaptureStudio")!=null;}
 void SetStartup(bool enabled){using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){if(enabled)key.SetValue("CaptureStudio",QuoteArgument(System.Reflection.Assembly.GetExecutingAssembly().Location)+" --background");else key.DeleteValue("CaptureStudio",false);}}
}
