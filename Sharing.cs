using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Windows.Forms;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Streams;

public partial class Studio {
 Button shareAction;
 DataTransferManager shareManager;
 StorageFile shareFile;
 bool preparingShare;
 [ComImport,Guid("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IDataTransferManagerInterop {
  IntPtr GetForWindow(IntPtr window,ref Guid iid);
  void ShowShareUIForWindow(IntPtr window);
 }
 void AddShareMenu(FlowLayoutPanel files){
  var popup=new ToolStripDropDown(){AutoClose=true,Padding=Padding.Empty,Margin=Padding.Empty};
  shareAction=ModernButton(files,"Partager","",delegate{},94,false);
  shareAction.Click+=delegate{if(popup.Visible){popup.Close();return;}while(popup.Items.Count>0){var item=popup.Items[0];popup.Items.RemoveAt(0);item.Dispose();}var panel=CreateSharePanel(delegate{popup.Close();});popup.Items.Add(new ToolStripControlHost(panel){AutoSize=false,Size=panel.Size,Padding=Padding.Empty,Margin=Padding.Empty});popup.Show(shareAction,new Point(shareAction.Width-popup.Width,shareAction.Height+6));};
  FormClosed+=delegate{popup.Dispose();};
  tips.SetToolTip(shareAction,"Partager l’image annotée avec une application compatible, ou la copier");
  FormClosed+=delegate{if(shareManager!=null){shareManager.DataRequested-=OnShareDataRequested;shareManager=null;}shareFile=null;};
 }
 void ChooseShareFavorites(){using(var dialog=CreateShareFavoritesDialog())dialog.ShowDialog(this);}
 // Keep the exported snapshot independent of further edits while the share sheet is open.
 string CreateShareSnapshot(){
  FinishInlineText(true);
  if(photo==null)throw new InvalidOperationException("Ouvrez une image ou faites une capture avant de partager.");
  string directory=Path.Combine(Path.GetTempPath(),"CaptureStudio","Partages");Directory.CreateDirectory(directory);
  foreach(string old in Directory.GetFiles(directory,"Capture-*.png"))try{if(File.GetLastWriteTimeUtc(old)<DateTime.UtcNow.AddDays(-1))File.Delete(old);}catch{}
  string path=Path.Combine(directory,"Capture-"+Guid.NewGuid().ToString("N")+".png");
  using(var bitmap=Render())bitmap.Save(path,ImageFormat.Png);return path;
 }
  System.Threading.Tasks.Task<StorageFile> ResolveShareFile(string path){
  var completion=new System.Threading.Tasks.TaskCompletionSource<StorageFile>();
  var operation=StorageFile.GetFileFromPathAsync(path);
  operation.Completed=delegate(Windows.Foundation.IAsyncOperation<StorageFile> result,Windows.Foundation.AsyncStatus state){try{completion.SetResult(result.GetResults());}catch(Exception ex){completion.SetException(ex);}};
  return completion.Task;
 }
 async void ShareWithWindows(){
  if(preparingShare||photo==null)return;preparingShare=true;shareAction.Enabled=false;
  try{
   string path=CreateShareSnapshot();var file=await ResolveShareFile(path);
   if(IsDisposed)return;
   var interop=InitializeShareManager();
   shareFile=file;interop.ShowShareUIForWindow(Handle);status.Text="Choisissez une application dans le panneau Partager de Windows.";
  }catch(Exception ex){status.Text="Partage Windows indisponible. Vous pouvez utiliser Copier ou Exporter.";MessageBox.Show(this,"Impossible d’ouvrir le partage Windows. Utilisez Copier pour coller l’image dans Discord ou une autre application, ou Exporter pour obtenir un PNG.\n\n"+ex.Message,"Partager l’image");}
  finally{preparingShare=false;if(!IsDisposed)RefreshEditorActions();}
 }
 IDataTransferManagerInterop InitializeShareManager(){
  var interop=(IDataTransferManagerInterop)WindowsRuntimeMarshal.GetActivationFactory(typeof(DataTransferManager));
  if(shareManager==null){Guid iid=new Guid("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C");IntPtr pointer=interop.GetForWindow(Handle,ref iid);try{shareManager=(DataTransferManager)Marshal.GetObjectForIUnknown(pointer);}finally{Marshal.Release(pointer);}shareManager.DataRequested+=OnShareDataRequested;}return interop;
 }
 void FillSharePackage(DataPackage data,StorageFile file){data.Properties.Title="Capture Studio";data.Properties.Description="Capture avec annotations";data.SetStorageItems(new IStorageItem[]{file});data.SetBitmap(RandomAccessStreamReference.CreateFromFile(file));}
 void OnShareDataRequested(DataTransferManager sender,DataRequestedEventArgs args){
  if(shareFile==null){args.Request.FailWithDisplayText("Préparez une image avant de partager.");return;}
  try{FillSharePackage(args.Request.Data,shareFile);}catch{args.Request.FailWithDisplayText("L’image n’est plus disponible. Relancez le partage depuis Capture Studio.");}
 }
 void ConfigureFileToolbarLayout(TableLayoutPanel root,TableLayoutPanel header,FlowLayoutPanel captureBar,FlowLayoutPanel files){
  header.RowCount=2;header.RowStyles.Add(new RowStyle(SizeType.Absolute,56));header.RowStyles.Add(new RowStyle(SizeType.Absolute,0));
  Action arrange=delegate{
   bool compact=ClientSize.Width<1200;header.SuspendLayout();
   header.ColumnStyles[1].Width=compact?0:524;
   if(compact){header.SetCellPosition(files,new TableLayoutPanelCellPosition(0,1));header.SetColumnSpan(files,2);header.SetColumnSpan(captureBar,2);}
   else{header.SetColumnSpan(captureBar,1);header.SetColumnSpan(files,1);header.SetCellPosition(files,new TableLayoutPanelCellPosition(1,0));}
   header.RowStyles[1].Height=compact?52:0;root.RowStyles[0].Height=compact?128:76;
   header.ResumeLayout(true);
  };Resize+=delegate{arrange();};arrange();
 }
}
