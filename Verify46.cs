using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;
partial class Easy{
 // Przeliczanie formatów mikrofonu (bez urządzeń): mono 44,1 kHz 16 bitów, stereo 48 kHz 24 bity,
 // float w WaveFormatExtensible, odrzucenie 8 bitów.
 static void CheckFormats(){
  var c=new MicFormat(new WaveFormat(44100,16,1));
  long frames=0;float peak=0;var buf=new byte[882];
  for(int k=0;k<100;k++){
   for(int i=0;i<441;i++){short v=(short)(0.5*32767*Math.Sin(2*Math.PI*440*(k*441+i)/44100.0));buf[2*i]=(byte)v;buf[2*i+1]=(byte)(v>>8);}
   frames+=c.Convert(buf,882)/8;peak=Math.Max(peak,c.Peak);
  }
  if(frames<47000||frames>48100||Math.Abs(peak-0.5f)>0.05f)throw new Exception("Mono 44.1k conversion: frames="+frames+" peak="+peak);
  // Porcje o zmiennej długości 10-100 ms: sygnał ciągły. Sinus 440 Hz o amplitudzie 0,5 przy 48 kHz
  // zmienia się między próbkami najwyżej o 0,0288; większy skok = zniekształcenie na styku porcji.
  var cv=new MicFormat(new WaveFormat(44100,16,1));var rnd=new Random(1);
  long pos=0,outFrames=0;float vPeak=0,maxStep=0,prev=float.NaN;
  while(pos<132300){
   int len=(int)Math.Min(rnd.Next(441,4411),132300-pos);var vb=new byte[len*2];
   for(int i=0;i<len;i++){short v=(short)(16384*Math.Sin(2*Math.PI*440*(pos+i)/44100.0));vb[2*i]=(byte)v;vb[2*i+1]=(byte)(v>>8);}
   pos+=len;int got=cv.Convert(vb,vb.Length)/8;
   for(int i=0;i<got;i++){float l=BitConverter.ToSingle(cv.Data,i*8);
    if(outFrames+i>2000){if(!float.IsNaN(prev))maxStep=Math.Max(maxStep,Math.Abs(l-prev));vPeak=Math.Max(vPeak,Math.Abs(l));}
    prev=l;}
   outFrames+=got;
  }
  if(maxStep>0.031f||vPeak>0.51f)throw new Exception("Variable chunks: step="+maxStep+" peak="+vPeak);
  var c24=new MicFormat(new WaveFormat(48000,24,2));
  var b24=new byte[]{0x00,0x00,0x40, 0x00,0x00,0xC0};// L=+0.5, R=-0.5
  if(c24.Convert(b24,6)!=8||BitConverter.ToSingle(c24.Data,0)!=0.5f||BitConverter.ToSingle(c24.Data,4)!=-0.5f)throw new Exception("24-bit conversion");
  var cf=new MicFormat(new WaveFormatExtensible(48000,32,2));
  var bf=new byte[8];Buffer.BlockCopy(new[]{0.25f,-0.75f},0,bf,0,8);
  if(cf.Convert(bf,8)!=8||BitConverter.ToSingle(cf.Data,4)!=-0.75f||cf.Peak!=0.75f)throw new Exception("Float extensible conversion");
  bool rejected=false;try{new MicFormat(new WaveFormat(48000,8,1));}catch{rejected=true;}
  if(!rejected)throw new Exception("8-bit format accepted");
  Console.WriteLine("Mic formats OK: 44.1k mono -> "+frames+" frames/s, peak "+peak.ToString("0.000")+"; variable chunks max step "+maxStep.ToString("0.0000"));
 }
 // VB-CABLE jako poprzednie wyjście (bez urządzeń): podmiana tylko w wierszach 1-3, w rolach z kablem.
 static void CheckCable(){
  Func<string,bool> isCable=id=>id=="CABLE";
  var plain=new[]{"A","A","B","S","0","H","M","M","M",""};
  var copy=(string[])plain.Clone();
  if(ReplaceCable(copy,"H",isCable)!=0||!copy.SequenceEqual(plain))throw new Exception("Cable replace without cable");
  var mixed=new[]{"CABLE","A","CABLE","CABLE","0","H","CABLE","CABLE","CABLE","CABLE"};
  if(ReplaceCable(mixed,"H",isCable)!=5||!mixed.SequenceEqual(new[]{"H","A","H","CABLE","0","H","CABLE","CABLE","CABLE","CABLE"}))throw new Exception("Cable replace failed: "+string.Join(",",mixed));
  // Treść pytania: cisza tylko przy kablu w obu rolach 0-1; „Pozostałe role” tylko przy niepełnej podmianie.
  string comm=CableQuestion(4),main=CableQuestion(3),all=CableQuestion(7);
  if(comm.Contains("nie słychać")||!comm.Contains("wyjście do rozmów")||!comm.Contains("Pozostałe role"))throw new Exception("Cable question (communications): "+comm);
  if(!main.Contains("nie słychać")||main.Contains("do rozmów")||!main.Contains("Pozostałe role"))throw new Exception("Cable question (default): "+main);
  if(!all.Contains("nie słychać")||!all.Contains("do rozmów")||all.Contains("Pozostałe role"))throw new Exception("Cable question (all): "+all);
  // Kabel tylko w jednej z ról 0-1 (konsola albo multimedia): bez „nie słychać”, z nazwą roli.
  string con=CableQuestion(1),mm=CableQuestion(2),conComm=CableQuestion(5);
  if(con.Contains("nie słychać")||!con.Contains("Część dźwięku")||!con.Contains("konsoli")||!con.Contains("Pozostałe role"))throw new Exception("Cable question (console): "+con);
  if(mm.Contains("nie słychać")||!mm.Contains("Część dźwięku")||!mm.Contains("multimediów")||!mm.Contains("Pozostałe role"))throw new Exception("Cable question (multimedia): "+mm);
  if(conComm.Contains("nie słychać")||!conComm.Contains("konsoli")||!conComm.Contains("do rozmów")||!conComm.Contains("Pozostałe role"))throw new Exception("Cable question (console+comm): "+conComm);
  // Komunikat po Stop: role ze słuchawkami w wierszach 1-3.
  if(KeptRoles(new[]{"H","S","S","","0","H","M","M","M",""})!=1||KeptRoles(new[]{"S","S","S","","0","H","M","M","M",""})!=0||KeptRoles(new[]{"H","H","H","","0","H","M","M","M",""})!=7)throw new Exception("KeptRoles failed");
  // 4.8: role do przywrócenia z przed-vbcable.txt - tylko role z kablem i tylko na urządzenie
  // przyjęte przez usable (bity 0-2 wyjście, 3-5 mikrofon); nazwy ról mikrofonu.
  Func<string,bool> usable=id=>id!=""&&id!="X";
  var snap=new[]{"A","X","C","M","N",""};
  if(RestorableRoles(snap,7,7,usable,usable)!=(1|4|8|16)||RestorableRoles(snap,0,0,usable,usable)!=0||RestorableRoles(snap,2,4,usable,usable)!=0||RestorableRoles(snap,4,1,usable,usable)!=(4|8))throw new Exception("RestorableRoles failed");
  // Kierunek: ID mikrofonu w wierszu wyjścia (i odwrotnie) odrzucane osobnym filtrem.
  Func<string,bool> isOut=id=>id.StartsWith("O"),isMic=id=>id.StartsWith("M");
  if(RestorableRoles(new[]{"M1","O2","O3","O1","M2","M3"},7,7,isOut,isMic)!=(2|4|16|32)||RestorableRoles(new[]{"M1","M2","M3","O1","O2","O3"},7,7,isOut,isMic)!=0)throw new Exception("RestorableRoles direction failed");
  // Komunikat bez kabla: wyłączony (cały albo jedna strona), zapisane urządzenia, restart.
  if(!NoCableText(true,false,true).StartsWith("VB-CABLE jest wyłączony")||!NoCableText(true,true,false).StartsWith("Część VB-CABLE")||!NoCableText(false,false,true).Contains("Zapisano")||!NoCableText(false,false,false).Contains("Uruchom ponownie")||!NoCableText(false,true,true).Contains("Uruchom ponownie"))throw new Exception("NoCableText failed");
  if(MicWhat(3)!="mikrofon"||MicWhat(1)!="mikrofon"||MicWhat(4)!="mikrofon do rozmów")throw new Exception("MicWhat failed");
  if(CableNames(3,0)!="domyślne wyjście"||CableNames(0,4)!="mikrofon do rozmów"||CableNames(7,3)!="domyślne wyjście i wyjście do rozmów oraz mikrofon")throw new Exception("CableNames failed");
  Console.WriteLine("Cable default OK");
 }
 // Lista „Muzyka z” (bez urządzeń): tylko grające programy (nazwa bez rozróżniania wielkości liter),
 // źródło wybrane w trakcie pracy zostaje, null zamiast zbioru grających (błąd wyliczania wyjść w Sounding) = bez filtra.
 static void CheckAudible(){
  var sounding=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase){"spotify","chrome"};
  if(!Audible("Spotify",100,sounding,0)||!Audible("chrome",200,sounding,0))throw new Exception("Audible: playing program dropped");
  if(Audible("mmc",300,sounding,0)||Audible("bd_hub_ui",301,sounding,0)||Audible("NVIDIA Overlay",302,sounding,0))throw new Exception("Audible: silent program kept");
  if(!Audible("vlc",400,sounding,400)||Audible("vlc",400,sounding,401))throw new Exception("Audible: keep failed");
  if(!Audible("mmc",300,null,0))throw new Exception("Audible: null filter");
  Console.WriteLine("Audible OK");
 }
 // Pliki stanu i ustawień. Nie zmienia ustawień Windows: nieistniejące ID jest pomijane,
 // a w wierszu 4 jest bieżące domyślne wyjście z bieżącym wyciszeniem.
 static void CheckFiles(){
  string dir=AppDomain.CurrentDomain.BaseDirectory;
  string devices=Path.Combine(dir,"urzadzenia42.txt"),music=Path.Combine(dir,"muzyka42.txt"),settings=Path.Combine(dir,"ustawienia.txt");
  if(File.Exists(devices)||File.Exists(music))throw new Exception("Pliki stanu istnieją. Najpierw otwórz mikser, aby przywrócił ustawienia.");
  string[] backup=File.Exists(settings)?File.ReadAllLines(settings):null;
  string snapFile=Path.Combine(dir,"przed-vbcable.txt");
  // Prawdziwy zapis sprzed instalacji VB-CABLE nie może zniknąć: test przerywa pracę przed zmianami.
  if(File.Exists(snapFile))throw new Exception("przed-vbcable.txt istnieje. Otwórz mikser (zaproponuje przywrócenie) albo przenieś plik i uruchom test ponownie.");
  string[] outs=new string[3],mics=new string[3];bool outMuted;string plainOut=null;
  using(var en=new MMDeviceEnumerator()){
   for(int i=0;i<3;i++){
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))outs[i]=d.ID;
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Capture,(Role)i))mics[i]=d.ID;
   }
   using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia))outMuted=d.AudioEndpointVolume.Mute;
   // Przypadek 4 potrzebuje wyjścia z listy słuchawek, czyli spoza VB-CABLE (domyślne może być kablem).
   foreach(var d in en.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active))
    if(plainOut==null&&!IsCable(d))plainOut=d.ID;
  }
  string fake="{0.0.0.00000000}.{00000000-0000-0000-0000-000000000046}";
  try{
   string group=@"{test}|C:\fake\player.exe%b{00000000-0000-0000-0000-000000000000}";
   // 1. Oba pliki po awarii (format 4.6, głośniki w wierszu 4): brak poprzedniego wyjścia
   //    i czekająca głośność programu, którego nie ma.
   File.WriteAllLines(devices,new[]{fake,fake,fake,outs[1],outMuted?"1":"0",outs[1],mics[0],mics[1],mics[2],""});
   File.WriteAllLines(music,new[]{group+"\t0.5\t0"});
   using(var e=new Easy()){
    e.Show();for(int i=0;i<5;i++)Application.DoEvents();
    if(File.Exists(devices)||e.routing||!e.hint.Text.StartsWith("Nie znaleziono")||!e.hint.Text.Contains("Głośność programu"))throw new Exception("Missing device test failed: "+e.hint.Text);
    if(!File.Exists(music)||e.saved.Count!=1)throw new Exception("Pending music entry lost");
    for(int i=0;i<3;i++)if(e.Default(i)!=outs[i])throw new Exception("Default output changed");
    Console.WriteLine("Missing device OK: "+e.hint.Text);
    // Uszkodzone wiersze odrzucane w całości.
    File.WriteAllLines(music,new[]{"a\tNaN\t0","b\t0.5\tx","c\t1.5\t0","d\t0.5\t1"});
    e.LoadMusic();
    if(e.saved.Count!=1||!e.saved.ContainsKey("d"))throw new Exception("Invalid music lines accepted");
    e.saved.Clear();
    e.saved[group]=new Level{original=0.28125f,muted=true};
    if(!e.WriteMusic()||!File.ReadAllText(music).Contains("\t0.28125\t1"))throw new Exception("Music state write failed");
    e.saved.Clear();e.LoadMusic();
    if(e.saved.Count!=1||e.saved[group].original!=0.28125f||!e.saved[group].muted)throw new Exception("Music state read failed");
    e.saved.Clear();e.WriteMusic();
    if(File.Exists(music))throw new Exception("Music state not deleted");
    Console.WriteLine("Music state OK");
    e.Close();
   }
   // 2. Pusty wiersz 4 (nic nie było wyciszane): przywrócenie bez komunikatu o braku urządzenia.
   File.WriteAllLines(devices,new[]{outs[0],outs[1],outs[2],"","0",outs[1],mics[0],mics[1],mics[2],""});
   using(var e=new Easy()){
    e.Show();for(int i=0;i<5;i++)Application.DoEvents();
    if(File.Exists(devices)||e.routing||e.hint.Text.Contains("Nie znaleziono"))throw new Exception("Empty speakers line test failed: "+e.hint.Text);
    Console.WriteLine("No-mute restore OK: "+e.hint.Text);
    e.Close();
   }
   // 3. ustawienia.txt z urządzeniami, których nie ma: domyślne urządzenia, nic nie wyciszane,
   //    zapamiętany tryb VM; zapis odtwarza klucze.
   File.WriteAllLines(settings,new[]{"mic="+fake,"ears="+fake,"mute="+fake,"vm=1"});
   using(var e=new Easy()){
    if(e.mic.Items.Count>0&&e.mic.SelectedItem==null||e.ears.Items.Count>0&&e.ears.SelectedItem==null)throw new Exception("No device selected");
    if(e.Speakers()!=null||!e.vm.Checked)throw new Exception("Settings fallback failed");
    e.SaveSettings();
    var text=File.ReadAllText(settings);
    if(!text.Contains("vm=1")||!text.Contains("mute=\r\n")||text.Contains(fake))throw new Exception("Settings write failed: "+text);
    Console.WriteLine("Settings OK: mic "+e.mic.Text+", ears "+e.ears.Text);
    e.Close();
   }
   // 4. Słuchawki i wyciszane głośniki zapisane jako to samo urządzenie (np. słuchawki USB odłączone,
   //    odsłuch wrócił na głośniki): „Wycisz przy Start” wraca do „(nic nie wyciszaj)”, a lista
   //    wyciszania nie zawiera wybranych słuchawek.
   if(plainOut==null)throw new Exception("Brak aktywnego wyjścia spoza VB-CABLE.");
   File.WriteAllLines(settings,new[]{"mic=","ears="+plainOut,"mute="+plainOut,"vm=0"});
   using(var e=new Easy()){
    var hp=e.ears.SelectedItem as MMDevice;
    if(hp==null||hp.ID!=plainOut||e.Speakers()!=null)throw new Exception("Mute/ears conflict not resolved");
    if(e.muteList.Items.OfType<MMDevice>().Any(d=>d.ID==hp.ID))throw new Exception("Headphones present in mute list");
    // CableId: VB-CABLE po ID rozpoznany, nieistniejące i puste ID - nie.
    if(e.CableId(fake)||e.CableId("")||e.CableId(null)||e.cable!=null&&!e.CableId(e.cable.ID))throw new Exception("CableId failed");
    Console.WriteLine("Mute/ears conflict OK: "+e.muteList.Text);
    e.Close();
   }
   // 5. przed-vbcable.txt: z aktywnym VB-CABLE mikser go nie tworzy; SaveSnapshot zapisuje
   //    bieżące urządzenia; bez kabla w rolach zapis znika przy otwarciu bez pytania.
   using(var e=new Easy()){
    if(!e.activeCable)throw new Exception("Test wymaga aktywnego VB-CABLE.");
    if(File.Exists(snapFile)||e.snapshotSaved)throw new Exception("Snapshot saved with active cable");
    if(!e.SaveSnapshot())throw new Exception("SaveSnapshot failed");
    var lines=File.ReadAllLines(snapFile);
    if(!lines.SequenceEqual(outs.Concat(mics)))throw new Exception("Snapshot content: "+string.Join(",",lines));
    e.Close();
   }
   using(var e=new Easy()){
    bool asked=false;e.ask=t=>{asked=true;return false;};
    bool cableNow=e.CableRoles()!=0||e.CableMicRoles()!=0;
    e.Show();for(int i=0;i<5;i++)Application.DoEvents();
    if(File.Exists(snapFile))throw new Exception("Snapshot not deleted");
    if(!cableNow&&(asked||e.hint.Text.Contains("sprzed instalacji")))throw new Exception("Snapshot offer without cable roles: "+e.hint.Text);
    Console.WriteLine("Snapshot file OK"+(cableNow?" (kabel w rolach - bez sprawdzenia pytania)":""));
    e.Close();
   }
  }finally{
   if(File.Exists(devices))File.Delete(devices);
   if(File.Exists(music))File.Delete(music);
   if(File.Exists(snapFile))File.Delete(snapFile);
   if(backup!=null)File.WriteAllLines(settings,backup);else if(File.Exists(settings))File.Delete(settings);
  }
 }
 // Domyślne wyjście we wszystkich trzech rolach (ID, nazwa) oraz wyciszenie i głośność multimediów.
 static string DefaultOut(out bool muted,out float volume){
  using(var en=new MMDeviceEnumerator()){
   string ids="";
   for(int i=0;i<3;i++)using(var r=en.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))ids+=(i>0?" | ":"")+r.ID+(i==1?" ("+r.FriendlyName+")":"");
   using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,Role.Multimedia)){
    muted=d.AudioEndpointVolume.Mute;volume=d.AudioEndpointVolume.MasterVolumeLevelScalar;
   }
   return ids;
  }
 }
 public static void Check(){
 Application.EnableVisualStyles();
 CheckFormats();
 CheckCable();
 CheckAudible();
 CheckFiles();
 using(var probe=new Easy()){
  var s=probe.Sounding();
  if(s==null)throw new Exception("Sounding: brak listy wyjść");
  Console.WriteLine("Sounding: "+(s.Count==0?"(nic nie gra)":string.Join(", ",s.OrderBy(x=>x))));
  probe.Close();
 }
 // Start i Stop / zamknięcie okna przy zerowych suwakach, na urządzeniach wybranych w mikserze
 // (ustawienia.txt). Po Stop domyślne wyjście we wszystkich rolach, wyciszenie i głośność muszą wrócić.
 // Przy VB-CABLE w którejś roli Start pyta (okno Tak/Nie), a Stop celowo nie wraca na kabel,
 // więc próba sprzętowa jest pomijana jawnie.
 using(var probe=new Easy())if(probe.CableRoles()!=0){
  Console.WriteLine("SKIP Start/Stop: domyślne wyjście Windows to VB-CABLE ("+CableWhat(probe.CableRoles())+"). Ustaw głośniki i uruchom test ponownie.");
  probe.Close();return;
 }
 for(int k=0;k<2;k++){
 using(var e=new Easy()){
 e.Show();Application.DoEvents();
 var sp=e.Speakers();
 bool muteBefore;float volBefore;string defBefore=DefaultOut(out muteBefore,out volBefore);
 bool spBefore=sp!=null&&sp.AudioEndpointVolume.Mute;
 if(e.routing)throw new Exception("Unexpected initial state");
 if(sp!=null&&spBefore)throw new Exception("Odcisz w Windows głośniki wybrane w polu „Wycisz przy Start” i uruchom test ponownie.");
 e.volume[0].Value=e.volume[1].Value=0;
 try{
 e.start.PerformClick();
 for(int i=0;i<15;i++){Thread.Sleep(65);Application.DoEvents();}
 if(!e.running||e.output!=null||(sp!=null&&!sp.AudioEndpointVolume.Mute))throw new Exception("Start failed: "+e.hint.Text);
 Console.WriteLine("Start "+e.status.Text+" headphones "+e.ears.Text+" muted "+(sp==null?"(nic)":sp.AudioEndpointVolume.Mute.ToString()));
 if(k==0)e.start.PerformClick();else e.Close();
 Thread.Sleep(650);
 bool muteAfter;float volAfter;string defAfter=DefaultOut(out muteAfter,out volAfter);
 Console.WriteLine((k==0?"Stop ":"Close ")+defAfter+" mute="+muteAfter+" vol="+volAfter);
 if(defAfter!=defBefore||muteAfter!=muteBefore||Math.Abs(volAfter-volBefore)>0.001||(sp!=null&&sp.AudioEndpointVolume.Mute!=spBefore))throw new Exception("Restore failed");
 }finally{if(!e.IsDisposed)e.Close();}
 }}
 CheckCableFix();
 }
 // 4.8 na sprzęcie: VB-CABLE wstawiany tylko w rolę komunikacyjną wyjścia (rola 2), potem
 // (a) propozycja z przed-vbcable.txt, (b) Napraw z odmową, (c) Napraw ze zgodą.
 // Role 0-1 nie mogą się zmienić; finally przywraca wszystkie role wyjścia i mikrofonu.
 static void CheckCableFix(){
  string dir=AppDomain.CurrentDomain.BaseDirectory,snapFile=Path.Combine(dir,"przed-vbcable.txt");
  string[] outs=new string[3],mics=new string[3];string cableId=null;
  Func<int,string> now=i=>{using(var en=new MMDeviceEnumerator())using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))return d.ID;};
  using(var en=new MMDeviceEnumerator()){
   for(int i=0;i<3;i++){
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))outs[i]=d.ID;
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Capture,(Role)i))mics[i]=d.ID;
   }
   foreach(var d in en.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active))
    if(cableId==null&&IsCable(d)&&!d.FriendlyName.Contains("16"))cableId=d.ID;
  }
  if(cableId==null)throw new Exception("Brak aktywnego CABLE Input.");
  if(File.Exists(snapFile))throw new Exception("przed-vbcable.txt istnieje przed testem.");
  try{
   // (a) Zapis sprzed instalacji = bieżące urządzenia; kabel w roli 2.
   File.WriteAllLines(snapFile,outs.Concat(mics).ToArray());
   Route.Set(cableId,2);
   string question=null;
   using(var e=new Easy()){
    e.ask=t=>{question=t;return true;};
    e.Show();for(int i=0;i<5;i++)Application.DoEvents();
    if(question==null||!question.Contains("wyjście do rozmów")||question.Contains("mikrofon:"))throw new Exception("Snapshot question: "+question);
    if(now(2)!=outs[2]||now(0)!=outs[0]||now(1)!=outs[1]||File.Exists(snapFile)||!e.hint.Text.StartsWith("Przywrócono urządzenia sprzed instalacji"))throw new Exception("Snapshot restore failed: "+e.hint.Text);
    Console.WriteLine("Snapshot restore OK: "+e.hint.Text);
    e.Close();
   }
   // (b) i (c) Napraw bez zapisu.
   Route.Set(cableId,2);
   using(var e=new Easy()){
    e.Show();for(int i=0;i<5;i++)Application.DoEvents();
    if(!e.fixable||!e.hint.Text.Contains("Kliknij Napraw"))throw new Exception("Fix not offered: "+e.hint.Text);
    string text=null;e.ask=t=>{text=t;return false;};
    e.FixCable();
    if(text==null||now(2)!=cableId)throw new Exception("Fix refused but changed");
    string target=e.FixOutput().ID;
    // Użytkownik zmienia rolę 2 w Windows, gdy pytanie jest otwarte: po „Tak” rola zostaje nietknięta.
    if(target!=outs[2]){
     e.ask=t=>{Route.Set(outs[2],2);return true;};
     e.FixCable();
     if(now(2)!=outs[2])throw new Exception("Fix overwrote role changed during question");
     Console.WriteLine("Fix re-check OK");
     Route.Set(cableId,2);
    }else Console.WriteLine("SKIP Fix re-check: cel Napraw to bieżące wyjście do rozmów.");
    e.ask=t=>true;
    e.FixCable();
    if(now(2)!=target||now(0)!=outs[0]||now(1)!=outs[1]||!e.hint.Text.StartsWith("Ustawiono urządzenia Windows.")||e.CableRoles()!=0)throw new Exception("Fix failed: "+e.hint.Text);
    Console.WriteLine("Fix OK: "+e.hint.Text);
    e.Close();
   }
  }finally{
   if(File.Exists(snapFile))File.Delete(snapFile);
   using(var en=new MMDeviceEnumerator())for(int i=0;i<3;i++){
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))if(d.ID!=outs[i])Route.Set(outs[i],i);
    using(var d=en.GetDefaultAudioEndpoint(DataFlow.Capture,(Role)i))if(d.ID!=mics[i])Route.Set(mics[i],i);
   }
  }
 }}
class Verify{[STAThread]static void Main(){Easy.Check();}}
