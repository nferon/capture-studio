using System;using System.Drawing;using System.Windows.Forms;
sealed class RecordingController:Form {
 readonly Label state=new Label();readonly Button pause=new StudioButton();bool complete;
 protected override bool ShowWithoutActivation {get{return true;}}
 public RecordingController(Icon icon,Action toggle,Action stop){Icon=icon;Text="Vidéo — Capture Studio";ClientSize=new Size(360,88);FormBorderStyle=FormBorderStyle.FixedToolWindow;ShowInTaskbar=true;TopMost=true;BackColor=StudioTheme.Surface;ForeColor=StudioTheme.Text;Font=new Font("Segoe UI",9);StartPosition=FormStartPosition.Manual;state.Location=new Point(12,9);state.Size=new Size(335,22);state.Text="Enregistrement…";Controls.Add(state);pause.Text="Pause";pause.Bounds=new Rectangle(12,39,155,35);var finish=new StudioButton(){Text="Arrêter et enregistrer",Bounds=new Rectangle(180,39,167,35),Primary=true};pause.BackColor=StudioTheme.Background;pause.ForeColor=StudioTheme.Text;Controls.Add(pause);Controls.Add(finish);pause.Click+=delegate{toggle();};finish.Click+=delegate{stop();};FormClosing+=delegate(object sender,FormClosingEventArgs e){if(!complete){e.Cancel=true;stop();Hide();}};}
 public void UpdateState(bool paused,long ticks){pause.Text=paused?"Reprendre":"Pause";state.Text=(paused?"En pause · ":"● Enregistrement · ")+TimeSpan.FromTicks(ticks).ToString(@"mm\:ss");}
 public void Complete(){complete=true;Close();}
}
