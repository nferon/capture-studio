using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Diagnostics;

public class ShareDestination {
 public string Id,Name,AppId,Path;
 public override string ToString(){return Name;}
}
public static class ShareApplications {
 public static bool ValidAppId(string id){return id!=null&&Regex.IsMatch(id,@"\A[A-Za-z0-9._!{} -]{1,256}\z");}
 public static bool ValidFile(string path){if(String.IsNullOrWhiteSpace(path)||path.IndexOf('"')>=0||path.IndexOf('\r')>=0||path.IndexOf('\n')>=0)return false;try{return System.IO.Path.IsPathRooted(path)&&new[]{".exe",".lnk"}.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant())&&File.Exists(path);}catch{return false;}}
 public static List<ShareDestination> Installed(){
  var result=new List<ShareDestination>();object shell=null,folder=null,items=null;
  try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));dynamic app=shell;folder=app.NameSpace("shell:AppsFolder");if(folder==null)return result;dynamic directory=folder;items=directory.Items();dynamic entries=items;
   for(int i=0;i<(int)entries.Count;i++){object raw=null;try{raw=entries.Item(i);dynamic item=raw;string name=(string)item.Name;string id=Convert.ToString(item.ExtendedProperty("System.AppUserModel.ID"));string path=Convert.ToString(item.Path);if(String.IsNullOrWhiteSpace(name))continue;if(ValidAppId(id))result.Add(new ShareDestination(){Name=name,AppId=id});else if(ValidFile(path))result.Add(new ShareDestination(){Name=name,Path=path});}catch{}finally{if(raw!=null)Marshal.ReleaseComObject(raw);}}
  }finally{foreach(var value in new[]{items,folder,shell})if(value!=null)Marshal.ReleaseComObject(value);}
  return result.GroupBy(d=>d.AppId??d.Path,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).OrderBy(d=>d.Name,StringComparer.CurrentCultureIgnoreCase).ToList();
 }
 public static ProcessStartInfo Launch(ShareDestination destination){
  if(destination==null)throw new InvalidOperationException("Application introuvable.");
  if(ValidAppId(destination.AppId))return new ProcessStartInfo("explorer.exe","\"shell:AppsFolder\\"+destination.AppId+"\""){UseShellExecute=true};
  if(ValidFile(destination.Path))return new ProcessStartInfo(destination.Path){UseShellExecute=true};
  throw new InvalidOperationException("Cette application n’est plus disponible. Modifiez vos favoris de partage.");
 }
 [StructLayout(LayoutKind.Sequential)]struct IconSize {public int W,H;}
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface ImageFactory {void GetImage(IconSize size,int flags,out IntPtr image);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]static extern void SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out ImageFactory factory);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr obj);
 public static Image IconFor(ShareDestination destination){if(destination==null)return null;ImageFactory factory=null;IntPtr bitmap=IntPtr.Zero;try{string path=ValidAppId(destination.AppId)?"shell:AppsFolder\\"+destination.AppId:ValidFile(destination.Path)?destination.Path:null;if(path==null)return null;var id=typeof(ImageFactory).GUID;SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out factory);factory.GetImage(new IconSize(){W=64,H=64},4,out bitmap);return Image.FromHbitmap(bitmap);}catch{return null;}finally{if(bitmap!=IntPtr.Zero)DeleteObject(bitmap);if(factory!=null)Marshal.ReleaseComObject(factory);}}
}

sealed class ShareApplicationPicker:Form {
 readonly ListBox list=new ListBox();readonly TextBox search=new TextBox();readonly Label hint=new Label();List<ShareDestination> apps=new List<ShareDestination>();readonly Button add=new StudioButton();
 public ShareDestination Selected {get;private set;}
 public ShareApplicationPicker(Icon icon){
  Text="Ajouter une application";Icon=icon;Size=new Size(560,570);MinimumSize=new Size(480,460);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;Font=new Font("Segoe UI",10);BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var root=new TableLayoutPanel(){Dock=DockStyle.Fill,RowCount=5,ColumnCount=1,Padding=new Padding(16)};root.RowStyles.Add(new RowStyle(SizeType.Absolute,32));root.RowStyles.Add(new RowStyle(SizeType.Absolute,38));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,46));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));Controls.Add(root);
  root.Controls.Add(new Label(){Text="Rechercher une application installée",Dock=DockStyle.Fill},0,0);search.Dock=DockStyle.Fill;search.BackColor=StudioTheme.Surface;search.ForeColor=StudioTheme.Text;root.Controls.Add(search,0,1);list.Dock=DockStyle.Fill;list.BackColor=StudioTheme.Surface;list.ForeColor=StudioTheme.Text;list.IntegralHeight=false;root.Controls.Add(list,0,2);
  hint.Text="Chargement des applications…";hint.Dock=DockStyle.Fill;hint.ForeColor=StudioTheme.Secondary;root.Controls.Add(hint,0,3);
  var footer=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};root.Controls.Add(footer,0,4);var cancel=new StudioButton(){Text="Annuler",Width=100,DialogResult=DialogResult.Cancel};add.Text="Ajouter";add.Width=105;add.Enabled=false;var browse=new StudioButton(){Text="Parcourir le PC…",Width=170};foreach(var button in new Button[]{cancel,add,browse}){button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;footer.Controls.Add(button);}CancelButton=cancel;AcceptButton=add;
  search.TextChanged+=delegate{Filter();};list.SelectedIndexChanged+=delegate{add.Enabled=list.SelectedItem!=null;};add.Click+=delegate{AcceptSelected();};list.DoubleClick+=delegate{AcceptSelected();};
  browse.Click+=delegate{using(var file=new OpenFileDialog(){Title="Choisir le programme ou son raccourci",Filter="Applications et raccourcis|*.exe;*.lnk",CheckFileExists=true})if(file.ShowDialog(this)==DialogResult.OK&&ShareApplications.ValidFile(file.FileName)){Selected=new ShareDestination(){Name=Path.GetFileNameWithoutExtension(file.FileName),Path=file.FileName};DialogResult=DialogResult.OK;Close();}};
  Shown+=async delegate{try{apps=await System.Threading.Tasks.Task.Run(()=>ShareApplications.Installed());if(!IsDisposed)Filter();}catch{if(!IsDisposed)hint.Text="Liste indisponible. Utilisez Parcourir le PC…";}};
 }
 void Filter(){list.BeginUpdate();try{list.Items.Clear();foreach(var app in apps)if(app.Name.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0)list.Items.Add(app);hint.Text=list.Items.Count+" applications · ou choisissez un programme avec Parcourir le PC…";}finally{list.EndUpdate();}}
 void AcceptSelected(){var selected=list.SelectedItem as ShareDestination;if(selected==null)return;Selected=selected;DialogResult=DialogResult.OK;Close();}
}

public partial class Studio {
 static readonly string[] BuiltInShareApps={"Discord","WhatsApp","ChatGPT"};
 IEnumerable<ShareDestination> ShareDestinations(){foreach(var name in BuiltInShareApps)yield return new ShareDestination(){Id=name,Name=name};foreach(var entry in CaptureHost.preferences.ShareApplications??new ShareDestination[0])if(entry!=null&&!String.IsNullOrWhiteSpace(entry.Id)&&!String.IsNullOrWhiteSpace(entry.Name))yield return entry;}
 ShareDestination ResolveChatGpt(){try{return ShareApplications.Installed().FirstOrDefault(a=>a.Name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase));}catch{return null;}}
 void LaunchShareApp(ShareDestination app){if(app.Id=="Discord"||app.Id=="WhatsApp"){Process.Start(new ProcessStartInfo(app.Id=="Discord"?"discord:":"whatsapp:"){UseShellExecute=true});return;}if(app.Id=="ChatGPT"){var installed=ResolveChatGpt();if(installed!=null){Process.Start(ShareApplications.Launch(installed));return;}Process.Start(new ProcessStartInfo("https://chatgpt.com/"){UseShellExecute=true});return;}Process.Start(ShareApplications.Launch(app));}
 void CopyForDestination(ShareDestination app){FinishInlineText(true);if(photo==null)return;try{using(var bitmap=Render())Clipboard.SetImage(bitmap);}catch(Exception ex){MessageBox.Show(this,ex.Message,"Copie impossible");return;}try{LaunchShareApp(app);status.Text="Image copiée — collez-la avec Ctrl+V dans "+app.Name+". Aucun envoi automatique.";}catch{MessageBox.Show(this,"L’image est copiée. Ouvrez "+app.Name+" puis collez avec Ctrl+V. Vous pouvez modifier ce raccourci dans les favoris de partage.","Ouvrir "+app.Name);}}
}
public partial class Studio {
 Form CreateShareFavoritesDialog(){
  var dialog=new Form(){Icon=Icon,Text="Favoris de partage",Size=new Size(580,540),MinimumSize=new Size(540,460),StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false,Font=Font,BackColor=StudioTheme.Background,ForeColor=StudioTheme.Text};
  var root=new TableLayoutPanel(){Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(18)};root.RowStyles.Add(new RowStyle(SizeType.Absolute,60));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));dialog.Controls.Add(root);
  root.Controls.Add(new Label(){Text="Cochez vos applications habituelles. L’image est copiée, puis l’application s’ouvre : collez avec Ctrl+V et envoyez quand vous êtes prêt.",Dock=DockStyle.Fill},0,0);
  var list=new CheckedListBox(){Dock=DockStyle.Fill,CheckOnClick=true,BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text,BorderStyle=BorderStyle.None};root.Controls.Add(list,0,1);
  var custom=new List<ShareDestination>(CaptureHost.preferences.ShareApplications??new ShareDestination[0]);var chosen=new HashSet<string>(CaptureHost.preferences.ShareFavorites??new string[0]);
  Action preserve=delegate{chosen.Clear();foreach(ShareDestination item in list.CheckedItems)chosen.Add(item.Id);};
  Action fill=delegate{list.Items.Clear();foreach(var name in BuiltInShareApps)list.Items.Add(new ShareDestination(){Id=name,Name=name},chosen.Contains(name));foreach(var item in custom)if(item!=null)list.Items.Add(item,chosen.Contains(item.Id));};fill();
  var actions=new FlowLayoutPanel(){Dock=DockStyle.Fill};root.Controls.Add(actions,0,2);var add=new StudioButton(){Text="Ajouter une application…",Width=245};var remove=new StudioButton(){Text="Retirer ce raccourci",Width=245,Enabled=false};foreach(var button in new[]{add,remove}){button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;actions.Controls.Add(button);}
  list.SelectedIndexChanged+=delegate{var current=list.SelectedItem as ShareDestination;remove.Enabled=current!=null&&Array.IndexOf(BuiltInShareApps,current.Id)<0;};
  add.Click+=delegate{if(custom.Count>=20){MessageBox.Show(dialog,"Vous pouvez ajouter jusqu’à 20 applications.");return;}using(var picker=new ShareApplicationPicker(Icon)){if(picker.ShowDialog(dialog)!=DialogResult.OK)return;preserve();var item=picker.Selected;var known=custom.Find(x=>x!=null&&((!String.IsNullOrEmpty(item.AppId)&&x.AppId==item.AppId)||(!String.IsNullOrEmpty(item.Path)&&String.Equals(x.Path,item.Path,StringComparison.OrdinalIgnoreCase))));if(item.Name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase))chosen.Add("ChatGPT");else if(known!=null)chosen.Add(known.Id);else{item.Id="custom-"+Guid.NewGuid().ToString("N");custom.Add(item);chosen.Add(item.Id);}fill();}};
  remove.Click+=delegate{var item=list.SelectedItem as ShareDestination;if(item==null||Array.IndexOf(BuiltInShareApps,item.Id)>=0)return;preserve();custom.Remove(item);chosen.Remove(item.Id);fill();};
  var footer=new FlowLayoutPanel(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft};root.Controls.Add(footer,0,3);var cancel=new StudioButton(){Text="Annuler",Width=120,DialogResult=DialogResult.Cancel};var save=new StudioButton(){Text="Enregistrer",Width=140};foreach(var button in new[]{cancel,save}){button.BackColor=StudioTheme.Surface;button.ForeColor=StudioTheme.Text;footer.Controls.Add(button);}dialog.CancelButton=cancel;dialog.AcceptButton=save;
  save.Click+=delegate{preserve();CaptureHost.preferences.ShareApplications=custom.ToArray();CaptureHost.preferences.ShareFavorites=chosen.ToArray();CaptureHost.preferences.ShareAppsV2=true;CaptureHost.SavePreferences();dialog.DialogResult=DialogResult.OK;dialog.Close();};return dialog;
 }
}
