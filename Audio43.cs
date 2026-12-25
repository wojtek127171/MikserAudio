using System;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

class Feed {
 readonly BufferedWaveProvider q = new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(48000,2)){DiscardOnBufferOverflow=true};
 public bool buffered; bool ready;
 public volatile int gain;
 public volatile float sent;
 public void Clear(){q.ClearBuffer();ready=false;level=0;sent=0;}
 public volatile bool received;
 public volatile int level;
 public void Push(WaveInEventArgs a){
  if(q.BufferedDuration.TotalMilliseconds>145) q.ClearBuffer();
  q.AddSamples(a.Buffer,0,a.BytesRecorded);received=true;
 }
 byte[] buf=new byte[0];
 public void Add(float[] dst,int offset,int n){
  if(buf.Length<n*4)buf=new byte[n*4];
  if(buffered){
   if(!ready && q.BufferedBytes<Math.Max(30720,n*4))return;
   ready=q.BufferedBytes>=n*4;
  }
  q.Read(buf,0,n*4);
  float g=gain/100f, peak=0;
  for(int i=0;i<n;i++){
   float x=BitConverter.ToSingle(buf,i*4)*g;
   peak=Math.Max(peak,Math.Abs(x));
   dst[offset+i]+=x;
  }
  sent=Math.Max(sent,peak);
  level=Math.Max(level,(int)Math.Min(100,Math.Ceiling(peak*100)));
 }
}
// Przelicza porcję danych z dowolnego formatu WASAPI (PCM 16/24/32 bity albo float 32,
// 1 lub więcej kanałów, dowolna częstotliwość) na 48 kHz stereo float, czyli format Feed.
// Mono trafia na oba kanały, z wielokanałowego brane są dwa pierwsze kanały.
class MicFormat {
 readonly int channels,bytes,frameSize;
 readonly bool isFloat;
 readonly BufferedWaveProvider stage;
 readonly ISampleProvider resampled;
 float[] stereo=new float[0],outSamples=new float[0];
 byte[] outBytes=new byte[0];
 public float Peak;
 const int Reserve=64;
 public static bool IsFloat(WaveFormat f){
  var x=f as WaveFormatExtensible;
  return f.Encoding==WaveFormatEncoding.IeeeFloat||(x!=null&&x.SubFormat==NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_IEEE_FLOAT);
 }
 public MicFormat(WaveFormat f){
  channels=f.Channels;bytes=f.BitsPerSample/8;frameSize=f.BlockAlign;isFloat=IsFloat(f);
  var x=f as WaveFormatExtensible;
  bool pcm=f.Encoding==WaveFormatEncoding.Pcm||(x!=null&&x.SubFormat==NAudio.Dmo.AudioMediaSubtypes.MEDIASUBTYPE_PCM);
  if(channels<1||frameSize!=channels*bytes||(isFloat?bytes!=4:!pcm||(bytes!=2&&bytes!=3&&bytes!=4)))
   throw new Exception("Nieobsługiwany format mikrofonu: "+f.SampleRate+" Hz, "+f.BitsPerSample+" bitów, kanały: "+channels+".");
  if(f.SampleRate!=48000){
   stage=new BufferedWaveProvider(WaveFormat.CreateIeeeFloatWaveFormat(f.SampleRate,2)){DiscardOnBufferOverflow=true,ReadFully=false,BufferDuration=TimeSpan.FromSeconds(2)};
   resampled=new NAudio.Wave.SampleProviders.WdlResamplingSampleProvider(stage.ToSampleProvider(),48000);
  }
 }
 float Sample(byte[] b,int i){
  if(isFloat)return BitConverter.ToSingle(b,i);
  if(bytes==2)return BitConverter.ToInt16(b,i)/32768f;
  if(bytes==3)return ((b[i]<<8|b[i+1]<<16|b[i+2]<<24)>>8)/8388608f;
  return BitConverter.ToInt32(b,i)/2147483648f;
 }
 // Zwraca liczbę bajtów w Data (48 kHz stereo float). Peak = największa amplituda porcji.
 public byte[] Data{get{return outBytes;}}
 public int Convert(byte[] b,int count){
  int frames=count/frameSize;
  if(stereo.Length<frames*2)stereo=new float[frames*2];
  float peak=0;
  for(int n=0;n<frames;n++){
   int at=n*frameSize;
   float l=Sample(b,at),r=channels>1?Sample(b,at+bytes):l;
   stereo[2*n]=l;stereo[2*n+1]=r;
  }
  float[] src=stereo;int samples=frames*2;
  if(resampled!=null){
   var tmp=new byte[samples*4];Buffer.BlockCopy(stereo,0,tmp,0,samples*4);
   stage.AddSamples(tmp,0,tmp.Length);
   // Resampler dostaje prośbę tylko o tyle wyjścia, ile pokrywają dane w buforze, z zapasem
   // Reserve ramek. Przy niedoborze wejścia WDL zniekształca sygnał na styku porcji.
   int want=(int)((long)(stage.BufferedBytes/8-Reserve)*48000/stage.WaveFormat.SampleRate)*2;
   if(want<0)want=0;
   if(outSamples.Length<want)outSamples=new float[want];
   // Jeden odczyt na całą porcję: przy dzieleniu na kawałki każdy kolejny kawałek WDL
   // szacował wejście osobno i przy porcjach powyżej ~2000 ramek brakowało mu danych.
   samples=want>0?resampled.Read(outSamples,0,want):0;
   src=outSamples;
  }
  for(int i=0;i<samples;i++)peak=Math.Max(peak,Math.Abs(src[i]));
  Peak=peak;
  if(outBytes.Length<samples*4)outBytes=new byte[samples*4];
  Buffer.BlockCopy(src,0,outBytes,0,samples*4);
  return samples*4;
 }
}
class Bus:ISampleProvider {
 Feed[] inputs;
 public Bus(params Feed[] f){inputs=f;}
 public WaveFormat WaveFormat{get{return WaveFormat.CreateIeeeFloatWaveFormat(48000,2);}}
 public int Read(float[] b,int o,int n){
  Array.Clear(b,o,n);
  foreach(var f in inputs)f.Add(b,o,n);
  for(int i=o;i<o+n;i++)b[i]=Math.Max(-1f,Math.Min(1f,b[i]));
  return n;
 }
}




