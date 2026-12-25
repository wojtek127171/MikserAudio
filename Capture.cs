using System;
using System.Threading;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;
using NAudio.Wave;

[ComImport,Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IOperation {
 [PreserveSig] int GetActivateResult(out int hr,[MarshalAs(UnmanagedType.IUnknown)] out object obj);
}
[Guid("41D949AB-9862-444A-80F6-C261334DA5EB"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown),ComVisible(true)]
public interface ICompletion { [PreserveSig] int ActivateCompleted(IOperation op); }
[ComVisible(true),Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IAgileObject {}
[ClassInterface(ClassInterfaceType.None),ComVisible(true)]
public sealed class Activation:ICompletion,IAgileObject {
 [StructLayout(LayoutKind.Explicit,Size=24)] struct Variant{
  [FieldOffset(0)]public short type;
  [FieldOffset(8)]public int size;
  [FieldOffset(16)]public IntPtr data;
 }
 [DllImport("Mmdevapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
 static extern int ActivateAudioInterfaceAsync(string name,ref Guid iid,ref Variant v,ICompletion cb,out IOperation op);
 ManualResetEventSlim done=new ManualResetEventSlim();
 Exception error;
 IAudioClient result;
 public int ActivateCompleted(IOperation op){
  try{int hr; object obj;Marshal.ThrowExceptionForHR(op.GetActivateResult(out hr,out obj));Marshal.ThrowExceptionForHR(hr);result=(IAudioClient)obj;}
  catch(Exception e){error=e;}finally{done.Set();}return 0;
 }
 public AudioClient Open(int pid){
  var data=Marshal.AllocHGlobal(12);
  try{
   Marshal.Copy(new int[]{1,pid,0},0,data,3);
   var v=new Variant{type=65,size=12,data=data};
   Guid id=typeof(IAudioClient).GUID;IOperation op;
   Marshal.ThrowExceptionForHR(ActivateAudioInterfaceAsync(@"VAD\Process_Loopback",ref id,ref v,this,out op));
   if(!done.Wait(7000))throw new TimeoutException("Windows nie odpowiedział. Spróbuj ponownie.");
   GC.KeepAlive(op);if(error!=null)throw error;
   return new AudioClient(result);
  }finally{Marshal.FreeHGlobal(data);}
 }
}
class AppSound:IDisposable {
 volatile bool stop;
 public volatile Exception failure;
 Thread worker;
 public AppSound(int pid,Feed feed){
  worker=new Thread(new ThreadStart(delegate{
   try{
    using(var audio=new Activation().Open(pid)){
     audio.Initialize(AudioClientShareMode.Shared,AudioClientStreamFlags.Loopback,2000000,0,WaveFormat.CreateIeeeFloatWaveFormat(48000,2),Guid.Empty);
     var cap=audio.AudioCaptureClient;
     audio.Start();byte[] bytes=new byte[0];
     while(!stop){
      while(!stop&&cap.GetNextPacketSize()>0){
       int frames;AudioClientBufferFlags flags;
       var ptr=cap.GetBuffer(out frames,out flags);
       try{
        int n=frames*8;if(bytes.Length<n)bytes=new byte[n];
        if((flags&AudioClientBufferFlags.Silent)!=0)Array.Clear(bytes,0,n);else Marshal.Copy(ptr,bytes,0,n);
        feed.Push(new WaveInEventArgs(bytes,n));
       }finally{cap.ReleaseBuffer(frames);}
      }
      Thread.Sleep(5);
     }
     audio.Stop();
    }
   }catch(Exception e){failure=e;}
  }));worker.IsBackground=true;worker.Start();
 }
 public void Dispose(){stop=true;worker.Join(350);}
}
