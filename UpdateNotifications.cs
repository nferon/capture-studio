using System;
using System.Drawing;
using System.Windows.Forms;

sealed class UpdateNoticeForm:Form {protected override bool ShowWithoutActivation {get{return true;}}}

public partial class Studio {
 StudioRelease pendingUpdate;Timer updateNoticeTimer;Form updateNotice;bool updateTrayClickHooked;
 void QueueUpdateNotification(StudioRelease release){
  pendingUpdate=release;
  if(updateNoticeTimer==null){updateNoticeTimer=new Timer(){Interval=1000};updateNoticeTimer.Tick+=delegate{ShowPendingUpdateNotification();};FormClosed+=delegate{updateNoticeTimer.Dispose();if(updateNotice!=null&&!updateNotice.IsDisposed)updateNotice.Close();};}
  if(!CaptureWindows().Exists(w=>w.Visible&&w.WindowState!=FormWindowState.Minimized)){EnsureTray();tray.ShowBalloonTip(10000,"Capture Studio : mise à jour disponible","Version "+release.tag_name+" disponible. Cliquez pour ouvrir Capture Studio.",ToolTipIcon.Info);if(!updateTrayClickHooked){tray.BalloonTipClicked+=delegate{if(pendingUpdate!=null){Show();WindowState=FormWindowState.Normal;Activate();ShowPendingUpdateNotification();}};updateTrayClickHooked=true;}}
  updateNoticeTimer.Start();ShowPendingUpdateNotification();
 }
 void ShowPendingUpdateNotification(){
  if(pendingUpdate==null||IsDisposed)return;
  var owner=CaptureWindows().Find(w=>w.Visible&&w.WindowState!=FormWindowState.Minimized&&w.Enabled);if(owner==null||!Enabled||CaptureHost.capturing||CaptureHost.ocrBusy||VideoBusy||CaptureWindows().Exists(w=>w.adjustmentsOpen))return;
  if(updateNotice!=null&&!updateNotice.IsDisposed){pendingUpdate=null;updateNoticeTimer.Stop();return;}
  var release=pendingUpdate;pendingUpdate=null;updateNoticeTimer.Stop();updateNotice=CreateUpdateNotification(StudioUpdate.VersionFromTag(release.tag_name));updateNotice.Show(owner);
 }
 Form CreateUpdateNotification(Version version){
  var notice=new UpdateNoticeForm(){Text="Mise à jour de Capture Studio",Icon=Icon,ClientSize=new Size(500,205),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,StartPosition=FormStartPosition.CenterParent,BackColor=StudioTheme.Background,ForeColor=StudioTheme.Text,Font=new Font("Segoe UI",10)};
  notice.Controls.Add(new Label(){Text="La version "+version.ToString(3)+" est disponible",Font=new Font("Segoe UI",14,FontStyle.Bold),Location=new Point(20,18),Size=new Size(460,36)});
  notice.Controls.Add(new Label(){Text="Vous pouvez installer la mise à jour maintenant ou continuer votre travail. Vos captures ouvertes seront à enregistrer avant le redémarrage.",Location=new Point(20,65),Size=new Size(460,70)});
  var install=new StudioButton(){Text="Installer la mise à jour…",Location=new Point(20,150),Size=new Size(260,36),Primary=true};var later=new StudioButton(){Text="Plus tard",Location=new Point(300,150),Size=new Size(175,36),BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text};notice.Controls.Add(install);notice.Controls.Add(later);later.Click+=delegate{notice.Close();};install.Click+=async delegate{notice.Close();Show();WindowState=FormWindowState.Normal;Activate();await CheckUpdates(true);};notice.CancelButton=later;notice.AcceptButton=later;return notice;
 }
}
