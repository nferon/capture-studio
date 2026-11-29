using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Media Foundation interfaces are called through their documented IUnknown vtables.
// IMFAttributes slots 21/22/24; IMFSample slots 36/38/42; IMFSinkWriter slots 3..11.
public sealed class Mp4VideoWriter:IDisposable {
 IntPtr writer;int stream;bool started,finished,comOwned;long time;readonly int width,height;
 [DllImport("mfplat.dll",ExactSpelling=true)]static extern int MFStartup(int version,int flags);
 [DllImport("mfplat.dll",ExactSpelling=true)]static extern int MFShutdown();
 [DllImport("mfplat.dll",ExactSpelling=true)]static extern int MFCreateMediaType(out IntPtr type);
 [DllImport("mfplat.dll",ExactSpelling=true)]static extern int MFCreateSample(out IntPtr sample);
 [DllImport("mfplat.dll",ExactSpelling=true)]static extern int MFCreateMemoryBuffer(int length,out IntPtr buffer);
 [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern int MFCreateSinkWriterFromURL(string url,IntPtr stream,IntPtr attributes,out IntPtr writer);
 [DllImport("ole32.dll")]static extern int CoInitializeEx(IntPtr reserved,int mode);
 [DllImport("ole32.dll")]static extern void CoUninitialize();
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Simple(IntPtr self);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Attribute32(IntPtr self,ref Guid key,int value);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Attribute64(IntPtr self,ref Guid key,long value);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int AttributeGuid(IntPtr self,ref Guid key,ref Guid value);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int AddStream(IntPtr self,IntPtr type,out int index);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int SetInput(IntPtr self,int index,IntPtr type,IntPtr attributes);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int WriteSample(IntPtr self,int index,IntPtr sample);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int SetTime(IntPtr self,long value);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int AddBuffer(IntPtr self,IntPtr buffer);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int LockBuffer(IntPtr self,out IntPtr data,out int max,out int current);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int SetLength(IntPtr self,int length);
 static T Method<T>(IntPtr obj,int slot)where T:class{return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size),typeof(T))as T;}
 static void Check(int hr){if(hr<0)Marshal.ThrowExceptionForHR(hr);}
 static void Release(ref IntPtr p){if(p!=IntPtr.Zero){Marshal.Release(p);p=IntPtr.Zero;}}
 static void U32(IntPtr type,string key,int value){var id=new Guid(key);Check(Method<Attribute32>(type,21)(type,ref id,value));}
 static void U64(IntPtr type,string key,int high,int low){var id=new Guid(key);Check(Method<Attribute64>(type,22)(type,ref id,((long)high<<32)|(uint)low));}
 static void GUID(IntPtr type,string key,string value){var id=new Guid(key);var val=new Guid(value);Check(Method<AttributeGuid>(type,24)(type,ref id,ref val));}
 static IntPtr MediaType(int w,int h,int fps,bool output){IntPtr type;Check(MFCreateMediaType(out type));try{
  GUID(type,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73646976-0000-0010-8000-00aa00389b71");
  GUID(type,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5",output?"34363248-0000-0010-8000-00aa00389b71":"00000016-0000-0010-8000-00aa00389b71");
  U32(type,"e2724bb8-e676-4806-b4b2-a8d6efb44ccd",2);
  U64(type,"1652c33d-d6b2-4012-b834-72030849a37d",w,h);U64(type,"c459a2e8-3d2c-4e44-b132-fee5156c7bb0",fps,1);U64(type,"c6376a1e-8d0a-4027-be45-6d9a0ad39bb6",1,1);
  if(output)U32(type,"20332624-fb0d-4d9e-bd0d-cbf6786c102e",6000000);return type;
 }catch{Release(ref type);throw;}}
 public Mp4VideoWriter(string path,int w,int h,int fps){
  if(w<2||h<2||w%2!=0||h%2!=0||w>1920||h>1920)throw new ArgumentException("Dimensions vidéo non valides.");width=w;height=h;
  int hr=CoInitializeEx(IntPtr.Zero,0);if(hr>=0)comOwned=true;else if(hr!=unchecked((int)0x80010106))Check(hr);
  IntPtr input=IntPtr.Zero,output=IntPtr.Zero;try{Check(MFStartup(0x20070,0));started=true;Check(MFCreateSinkWriterFromURL(path,IntPtr.Zero,IntPtr.Zero,out writer));output=MediaType(w,h,fps,true);Check(Method<AddStream>(writer,3)(writer,output,out stream));input=MediaType(w,h,fps,false);Check(Method<SetInput>(writer,4)(writer,stream,input,IntPtr.Zero));Check(Method<Simple>(writer,5)(writer));}catch{Dispose();throw;}finally{Release(ref input);Release(ref output);}
 }
 public void AddFrame(Bitmap bitmap,long duration){
  if(finished||writer==IntPtr.Zero)throw new ObjectDisposedException("Mp4VideoWriter");if(bitmap.Width!=width||bitmap.Height!=height||duration<=0)throw new ArgumentException("Image vidéo non valide.");
  IntPtr buffer=IntPtr.Zero,sample=IntPtr.Zero;BitmapData data=null;bool locked=false;try{Check(MFCreateMemoryBuffer(width*height*4,out buffer));IntPtr dest;int max,current;Check(Method<LockBuffer>(buffer,3)(buffer,out dest,out max,out current));locked=true;
   data=bitmap.LockBits(new Rectangle(0,0,width,height),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);var row=new byte[width*4];
   // RGB32 video buffers are bottom-up; GDI+ bitmaps are top-down.
   for(int y=0;y<height;y++){Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);Marshal.Copy(row,0,IntPtr.Add(dest,(height-1-y)*row.Length),row.Length);}bitmap.UnlockBits(data);data=null;
   Check(Method<Simple>(buffer,4)(buffer));locked=false;Check(Method<SetLength>(buffer,6)(buffer,width*height*4));Check(MFCreateSample(out sample));Check(Method<AddBuffer>(sample,42)(sample,buffer));Check(Method<SetTime>(sample,36)(sample,time));Check(Method<SetTime>(sample,38)(sample,duration));Check(Method<WriteSample>(writer,6)(writer,stream,sample));time+=duration;
  }finally{if(data!=null)bitmap.UnlockBits(data);if(locked)Method<Simple>(buffer,4)(buffer);Release(ref sample);Release(ref buffer);}
 }
 public void Finish(){if(finished)return;Check(Method<Simple>(writer,11)(writer));finished=true;}
 public void Dispose(){Release(ref writer);if(started){MFShutdown();started=false;}if(comOwned){CoUninitialize();comOwned=false;}}
}
