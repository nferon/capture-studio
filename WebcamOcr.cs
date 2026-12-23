using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Windows.Devices.Enumeration;
using Windows.Graphics.Imaging;
using Windows.Media.Capture;
using Windows.Media.Capture.Frames;
using Windows.Media.MediaProperties;

public sealed class WebcamOcrDevice {
 public string Id,Name;
 public override string ToString(){return Name;}
}
// Device identities and images are held only for this dialog, never persisted.
public interface IWebcamOcrSource:IDisposable {
 Task<WebcamOcrDevice[]> FindAsync();Task StartAsync(string id);Task StopAsync();Bitmap TakeFrame();string Error{get;}
}
sealed class WindowsWebcamOcrSource:IWebcamOcrSource {
 static Task<T> Wait<T>(Windows.Foundation.IAsyncOperation<T> operation){var completion=new TaskCompletionSource<T>();operation.Completed=delegate(Windows.Foundation.IAsyncOperation<T> result,Windows.Foundation.AsyncStatus status){try{completion.TrySetResult(result.GetResults());}catch(Exception ex){completion.TrySetException(ex);}finally{result.Close();}};return completion.Task;}
 static Task Wait(Windows.Foundation.IAsyncAction operation){var completion=new TaskCompletionSource<bool>();operation.Completed=delegate(Windows.Foundation.IAsyncAction result,Windows.Foundation.AsyncStatus status){try{result.GetResults();completion.TrySetResult(true);}catch(Exception ex){completion.TrySetException(ex);}finally{result.Close();}};return completion.Task;}
 readonly SemaphoreSlim lifecycle=new SemaphoreSlim(1,1);readonly object frames=new object();MediaCapture capture;MediaFrameReader reader;Bitmap latest;bool accepting,disposed;int converting;long previousFrame;string error;
 public string Error{get{lock(frames)return error;}}
 public async Task<WebcamOcrDevice[]> FindAsync(){var devices=await Wait(DeviceInformation.FindAllAsync(DeviceClass.VideoCapture));return devices.Select(d=>new WebcamOcrDevice(){Id=d.Id,Name=d.Name}).ToArray();}
 public async Task StartAsync(string id){
  await lifecycle.WaitAsync();try{Exception failure=null;try{
   if(disposed)throw new ObjectDisposedException("Webcam");await StopCore();
   capture=new MediaCapture();capture.Failed+=Failed;
   await Wait(capture.InitializeAsync(new MediaCaptureInitializationSettings(){VideoDeviceId=id,StreamingCaptureMode=StreamingCaptureMode.Video,SharingMode=MediaCaptureSharingMode.SharedReadOnly,MemoryPreference=MediaCaptureMemoryPreference.Cpu}));
   if(disposed)throw new OperationCanceledException();
   var source=capture.FrameSources.Values.FirstOrDefault(s=>s.Info.SourceKind==MediaFrameSourceKind.Color&&s.Info.MediaStreamType==MediaStreamType.VideoPreview)??capture.FrameSources.Values.FirstOrDefault(s=>s.Info.SourceKind==MediaFrameSourceKind.Color);
   if(source==null)throw new InvalidOperationException("Cette caméra ne fournit pas d’image couleur utilisable.");
   var format=source.CurrentFormat.VideoFormat;double ratio=Math.Min(1,1920.0/Math.Max(format.Width,format.Height));
   var size=new BitmapSize(){Width=(uint)Math.Max(1,(int)(format.Width*ratio)),Height=(uint)Math.Max(1,(int)(format.Height*ratio))};
   reader=await Wait(capture.CreateFrameReaderAsync(source,MediaEncodingSubtypes.Bgra8,size));reader.AcquisitionMode=MediaFrameReaderAcquisitionMode.Realtime;reader.FrameArrived+=FrameArrived;
   lock(frames){accepting=true;error=null;}previousFrame=0;
   if(await Wait(reader.StartAsync())!=MediaFrameReaderStartStatus.Success)throw new InvalidOperationException("La caméra n’a pas pu démarrer. Fermez les autres applications qui l’utilisent puis réessayez.");
  }catch(Exception ex){failure=ex;}if(failure!=null){await StopCore();System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();}}finally{lifecycle.Release();}
 }
 void Failed(MediaCapture sender,MediaCaptureFailedEventArgs args){lock(frames)if(sender==capture)error="La caméra a été déconnectée ou n’est plus disponible.";}
 void FrameArrived(MediaFrameReader sender,MediaFrameArrivedEventArgs args){
  long now=System.Diagnostics.Stopwatch.GetTimestamp();if((now-Interlocked.Read(ref previousFrame))/(double)System.Diagnostics.Stopwatch.Frequency<.1||Interlocked.CompareExchange(ref converting,1,0)!=0)return;
  Bitmap image=null;try{
   lock(frames)if(!accepting||sender!=reader)return;
   using(var frame=sender.TryAcquireLatestFrame()){
    var bitmap=frame==null||frame.VideoMediaFrame==null?null:frame.VideoMediaFrame.SoftwareBitmap;if(bitmap==null)return;
    using(var converted=SoftwareBitmap.Convert(bitmap,BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore)){
     int width=converted.PixelWidth,height=converted.PixelHeight;if(width<=0||height<=0||(long)width*height>4000000)throw new InvalidOperationException("Image caméra trop grande.");
     byte[] bytes=new byte[checked(width*height*4)];var buffer=new Windows.Storage.Streams.Buffer((uint)bytes.Length);converted.CopyToBuffer(buffer);using(var dataReader=Windows.Storage.Streams.DataReader.FromBuffer(buffer))dataReader.ReadBytes(bytes);image=new Bitmap(width,height,PixelFormat.Format32bppRgb);
     var data=image.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppRgb);try{for(int y=0;y<height;y++)Marshal.Copy(bytes,y*width*4,IntPtr.Add(data.Scan0,y*data.Stride),width*4);}finally{image.UnlockBits(data);}
    }
   }
   lock(frames){if(accepting&&sender==reader){if(latest!=null)latest.Dispose();latest=image;image=null;Interlocked.Exchange(ref previousFrame,now);}}
  }catch{lock(frames)if(accepting&&sender==reader)error="Le flux de la caméra a été interrompu. Arrêtez puis réactivez la caméra.";}
  finally{if(image!=null)image.Dispose();Interlocked.Exchange(ref converting,0);}
 }
 public Bitmap TakeFrame(){lock(frames){var result=latest;latest=null;return result;}}
 async Task StopCore(){
  lock(frames){accepting=false;if(latest!=null){latest.Dispose();latest=null;}}
  if(reader!=null){var old=reader;reader=null;old.FrameArrived-=FrameArrived;try{await Wait(old.StopAsync());}catch{}finally{old.Dispose();}}
  if(capture!=null){capture.Failed-=Failed;capture.Dispose();capture=null;}
 }
 public async Task StopAsync(){await lifecycle.WaitAsync();try{await StopCore();}finally{lifecycle.Release();}}
 public void Dispose(){disposed=true;var cleanup=StopAsync();cleanup.ContinueWith(t=>{var ignored=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);}
}

public sealed class WebcamOcrDialog:Form {
 readonly IWebcamOcrSource source;readonly ComboBox devices;readonly Button activate,freeze;readonly Label state;readonly PictureBox preview;readonly System.Windows.Forms.Timer timer;bool busy,active,closing,stopped;Bitmap captured;
 public WebcamOcrDialog(IWebcamOcrSource camera,Icon icon){
  source=camera;Icon=icon;Text="OCR depuis la webcam — Capture Studio";Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;Size=new Size(960,740);MinimumSize=new Size(660,560);BackColor=StudioTheme.Background;ForeColor=StudioTheme.Text;
  var root=new TableLayoutPanel(){Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,RowCount=4};root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,76));root.RowStyles.Add(new RowStyle(SizeType.Absolute,52));Controls.Add(root);
  devices=new StudioComboBox(){Name="WebcamDevices",Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,Enabled=false,BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text};root.Controls.Add(devices,0,0);
  preview=new PictureBox(){Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=StudioTheme.Canvas};root.Controls.Add(preview,0,1);
  state=new Label(){Dock=DockStyle.Fill,Text="Recherche des caméras… La caméra est éteinte.",ForeColor=StudioTheme.Secondary};root.Controls.Add(state,0,2);
  var actions=new FlowLayoutPanel(){Dock=DockStyle.Fill,WrapContents=false};root.Controls.Add(actions,0,3);
  activate=new StudioButton(){Name="ActivateWebcam",Text="Activer la caméra",Width=195,Height=36,Enabled=false,BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text};freeze=new StudioButton(){Name="FreezeWebcam",Text="Figer l’image",Width=165,Height=36,Enabled=false,BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text};var cancel=new StudioButton(){Text="Annuler",Width=115,Height=36,BackColor=StudioTheme.Surface,ForeColor=StudioTheme.Text};actions.Controls.AddRange(new Control[]{activate,freeze,cancel});CancelButton=cancel;cancel.Click+=delegate{Close();};activate.Click+=async delegate{await ToggleCamera();};freeze.Click+=async delegate{await Freeze();};
  timer=new System.Windows.Forms.Timer(){Interval=100};timer.Tick+=async delegate{if(closing||busy)return;if(source.Error!=null){string message=source.Error;await StopCamera();if(!closing&&!IsDisposed)state.Text=message;return;}var next=source.TakeFrame();if(next==null)return;var old=preview.Image;preview.Image=next;if(old!=null)old.Dispose();freeze.Enabled=active&&!busy;state.Text="Caméra active — cadrez le texte, puis figez l’image. Aucun son ni enregistrement.";};
  Shown+=async delegate{try{var found=await source.FindAsync();if(closing||IsDisposed)return;devices.Items.AddRange(found);if(found.Length>0){devices.SelectedIndex=0;devices.Enabled=activate.Enabled=true;state.Text="Caméra éteinte. Activez-la pour cadrer le texte. L’OCR est traité sur ce PC.";}else state.Text="Aucune webcam détectée. Branchez une caméra puis rouvrez ce module.";}catch{if(!closing)state.Text="Impossible de lister les caméras. Vérifiez les autorisations caméra de Windows.";}};
  FormClosing+=async delegate(object sender,FormClosingEventArgs e){if(stopped)return;e.Cancel=true;if(closing)return;closing=true;activate.Enabled=freeze.Enabled=devices.Enabled=false;state.Text="Arrêt de la caméra…";timer.Stop();try{await source.StopAsync();}catch{}finally{stopped=true;if(!IsDisposed)Close();}};
  Disposed+=delegate{timer.Dispose();source.Dispose();if(preview.Image!=null)preview.Image.Dispose();if(captured!=null)captured.Dispose();};
 }
 async Task ToggleCamera(){
  if(busy||closing)return;if(active){await StopCamera();return;}if(devices.SelectedItem==null)return;busy=true;devices.Enabled=activate.Enabled=false;var oldImage=preview.Image;preview.Image=null;if(oldImage!=null)oldImage.Dispose();state.Text="Activation de la caméra…";
  try{await source.StartAsync(((WebcamOcrDevice)devices.SelectedItem).Id);if(closing)return;active=true;activate.Text="Arrêter la caméra";state.Text="Caméra active — en attente d’image…";timer.Start();}
  catch(Exception ex){if(!closing)state.Text=ex is UnauthorizedAccessException?"Accès caméra refusé. Autorisez les applications de bureau dans Paramètres Windows → Confidentialité et sécurité → Caméra.":"Caméra indisponible. Vérifiez son branchement, les autorisations Windows et les autres applications qui l’utilisent.";}
  finally{busy=false;if(!closing){activate.Enabled=true;devices.Enabled=!active;}}
 }
 async Task<bool> StopCamera(){timer.Stop();active=false;freeze.Enabled=false;activate.Enabled=false;try{await source.StopAsync();}catch{if(!closing&&!IsDisposed)state.Text="Impossible de terminer l’arrêt de la caméra. Fermez ce module avant de réessayer.";return false;}if(closing||IsDisposed)return true;activate.Text="Activer la caméra";activate.Enabled=devices.Enabled=true;state.Text="Caméra éteinte. Vous pouvez choisir une autre caméra ou la réactiver.";return true;}
 async Task Freeze(){if(busy||!active||preview.Image==null||closing)return;busy=true;activate.Enabled=freeze.Enabled=false;captured=new Bitmap(preview.Image);if(!await StopCamera()){busy=false;return;}if(closing)return;stopped=true;DialogResult=DialogResult.OK;Close();}
 public Bitmap TakeImage(){var result=captured;captured=null;return result;}
}

public partial class Studio {
 protected virtual IWebcamOcrSource CreateWebcamOcrSource(){return new WindowsWebcamOcrSource();}
 async void StartWebcamOcr(){
  var host=CaptureHost;if(host.ocrBusy||host.capturing)return;host.ocrBusy=true;
  try{using(var camera=new WebcamOcrDialog(CreateWebcamOcrSource(),Icon)){
   if(camera.ShowDialog(this)!=DialogResult.OK)return;
   using(var image=camera.TakeImage()){
    if(image==null)return;using(var picker=new OcrImagePicker(image,Icon)){
     if(picker.ShowDialog(this)!=DialogResult.OK)return;
     using(var input=image.Clone(picker.Selection,PixelFormat.Format32bppArgb)){
      status.Text="Extraction locale du texte de la webcam…";string text=await ExtractOcrText(input);if(IsDisposed)return;
      using(var result=CreateOcrDialog(String.IsNullOrWhiteSpace(text)?"Aucun texte détecté. Réessayez avec une image plus nette ou mieux éclairée.":text))result.ShowDialog(this);
     }
    }
   }
  }}catch(Exception ex){if(!IsDisposed)MessageBox.Show(this,ex.Message,"OCR depuis la webcam");}finally{host.ocrBusy=false;}
 }
}
