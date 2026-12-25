using System;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using NAudio.Wave;

partial class Easy:Form {
 class Source {
  public int pid;
  public string name;
  public override string ToString(){return name;}
 }
 MMDeviceEnumerator dev=new MMDeviceEnumerator();
 // Pole „Wycisz przy Start”: pierwsza pozycja to tekst NoMute, dalej urządzenia wyjściowe.
 ComboBox muteList;
 const string NoMute="(nic nie wyciszaj)";
 MMDevice Speakers(){return muteList.SelectedItem as MMDevice;}
 ComboBox mic,ears,apps;
 Label status,hint;
 Button start,mute,refresh;
 TrackBar[] volume=new TrackBar[2];
 ProgressBar[] peak=new ProgressBar[2];
 Color ink=Color.FromArgb(17,24,36),soft=Color.FromArgb(182,200,220),mint=Color.FromArgb(95,235,192),panel=Color.FromArgb(43,56,78);
 Timer tick=new Timer{Interval=80};
 Feed voice,song;
 AppSound capture;
 WasapiCapture input;
 WasapiOut output;
 bool running;
 Label cableInfo;
 WasapiCapture checkCable;
 volatile float cablePeak;
 volatile int packets;
 int silentTicks;
 Process selected;
 bool silent,mutedMic,paused;
 Button micMute;
 int count;
 T Add<T>(T c,int x,int y,int w,int h) where T:Control{c.SetBounds(x,y,w,h);Controls.Add(c);return c;}
 Label TextAt(string s,int x,int y,int w,int h,float size,Color color){
  return Add(new Label{Text=s,ForeColor=color,Font=new Font("Segoe UI",size),TextAlign=ContentAlignment.MiddleLeft},x,y,w,h);
 }
 Button Btn(string s,int x,int y,int w,EventHandler action){
  var b=Add(new Button{Text=s,BackColor=panel,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand},x,y,w,40);
  b.FlatAppearance.BorderSize=0;b.Click+=action;return b;
 }
 ComboBox ListAt(string label,int y,int width){
  TextAt(label,26,y,145,34,10,soft);
  return Add(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White},172,y+4,width,30);
 }
 void Slider(int i,string title,int val){
  int y=395+i*48;
  var caption=TextAt(title,26,y,148,34,11,Color.White);
  if(i==1)musicLabel=caption;
  var num=TextAt(val+"%",455,y,52,34,10,mint);
  peak[i]=Add(new ProgressBar(),510,y+10,100,15);
  var s=volume[i]=Add(new TrackBar{Maximum=100,Value=val,AutoSize=false,TickStyle=TickStyle.None},169,y+5,275,30);
  s.ValueChanged+=delegate{num.Text=s.Value+"%";Gains();};
 }
 public Easy(){
  Text="Mikser stereo  •  4.8.1  •  VB-CABLE";BackColor=ink;Font=new Font("Segoe UI",10);
  ClientSize=new Size(636,796);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  TextAt("Mikser stereo",23,10,220,52,21,Color.White);// Węższe niż 250: pole tytułu zasłaniało początek „WERSJA”.
  TextAt("WERSJA 4.8.1",250,20,130,35,10,mint);
  status=TextAt("Zatrzymany",430,15,186,46,11,soft);
  mic=ListAt("Mikrofon",79,438);
  ears=ListAt("Słuchawki",122,438);
  muteList=ListAt("Wycisz przy Start",165,438);
  apps=ListAt("Muzyka z",208,326);
  refresh=Btn("Odśwież",505,204,105,delegate{Programs();if(running)ChangeMusic();});
  TextAt("Przeglądarka udostępnia dźwięk wszystkich kart. Rozmowę prowadź w innej aplikacji.",26,250,584,46,10,soft);
  hint=TextAt("",26,293,582,64,10,Color.FromArgb(255,205,127));
  // Widoczny tylko przy ostrzeżeniu o VB-CABLE i poza pracą miksera (Poll); podpowiedź się wtedy zwęża.
  fix=Btn("Napraw",505,305,105,delegate{FixCable();});fix.Visible=false;
  section=TextAt("GŁOS DO ROZMOWY   /   MUZYKA W SŁUCHAWKACH I VM",26,356,550,33,10,mint);
  Slider(0,"Twój głos",30);Slider(1,"Muzyka",8);
  start=Btn("Start",26,497,142,delegate{if(checking||output!=null||routing)Stop();else BeginMix();});
  start.BackColor=mint;start.ForeColor=ink;
  micMute=Btn("Wycisz mikrofon",178,497,182,delegate{mutedMic=!mutedMic;Gains();});
  mute=Btn("Wycisz muzykę",370,497,240,delegate{silent=!silent;Gains();});
  Btn("Dźwięk Windows",26,564,180,delegate{Process.Start("ms-settings:sound");});
  Btn("Mikser Windows",217,564,180,delegate{Process.Start("ms-settings:apps-volume");});
  testMic=Btn("Test mikrofonu",408,564,202,delegate{if(checking)Stop();else TestMic();});
  vm=Add(new CheckBox{Text="Tryb VM   •   Start ustawia CABLE Output jako mikrofon Windows",Checked=false,ForeColor=mint},26,607,590,32);
  vmState=TextAt("",26,640,588,55,10,soft);
  TextAt("Stop przywraca poprzednie urządzenia (zamiast VB-CABLE - słuchawki). W VM pozostaw „Zdalne audio”.",26,700,590,52,10,soft);
  cableInfo=TextAt("CABLE Output   •   pomiar po starcie",26,746,590,40,10,mint);
  var outputs=dev.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active).ToArray();
  var inputs=dev.EnumerateAudioEndPoints(DataFlow.Capture,DeviceState.Active).ToArray();
  // VB-CABLE rozpoznawany po nazwie sterownika (Windows jej nie tłumaczy); wariant 16-kanałowy pomijany.
  cable=outputs.FirstOrDefault(x=>x.FriendlyName.Contains("VB-Audio Virtual Cable")&&!x.FriendlyName.Contains("16"));
  receiver=inputs.FirstOrDefault(x=>x.FriendlyName.Contains("VB-Audio Virtual Cable"));
  activeCable=outputs.Any(IsCable)||inputs.Any(IsCable);
  // Któraś strona kabla zainstalowana, ale wyłączona (lub odłączona) w Windows, także gdy druga
  // jest aktywna. Urządzenia „NotPresent” po odinstalowaniu sterownika się nie liczą.
  try{cableOff=dev.EnumerateAudioEndPoints(DataFlow.All,DeviceState.Disabled|DeviceState.Unplugged).Any(IsCable);}catch{}
  // Z list wypada tylko VB-CABLE; inne urządzenia VB-Audio (np. VoiceMeeter) zostają.
  foreach(var x in inputs.Where(d=>!IsCable(d)))mic.Items.Add(x);
  outputChoices=outputs.Where(d=>!IsCable(d)).ToArray();
  foreach(var x in outputChoices)ears.Items.Add(x);
  LoadSettings();
  // Bez VB-CABLE: zapis domyślnych urządzeń, żeby po instalacji sterownika (który zwykle
  // przejmuje wyjście i mikrofon) można je było przywrócić (OfferSnapshot).
  if(!activeCable&&!File.Exists(state))snapshotSaved=SaveSnapshot();
  // Najpierw przebudowa listy wyciszania (bez wybranych słuchawek), potem zapis ustawień.
  ears.SelectionChangeCommitted+=delegate{var sp=Speakers();RebuildMuteList(sp==null?null:sp.ID);};
  Programs();Ready();
  vm.CheckedChanged+=delegate{if(!checking)Ready();SaveSettings();};
  foreach(var c in new[]{mic,ears,muteList})c.SelectionChangeCommitted+=delegate{if(!running&&!checking&&!routing)Ready();SaveSettings();};
  apps.SelectionChangeCommitted+=delegate{if(running)ChangeMusic();};
  tick.Tick+=delegate{Poll();};tick.Start();
  FormClosing+=(sender,args)=>{
   tick.Stop();Stop();
   if(routing&&args.CloseReason==CloseReason.UserClosing&&MessageBox.Show(this,hint.Text+"\nZamknąć mimo to? Ustawienia zostaną ponownie sprawdzone przy otwarciu.","Przywracanie dźwięku",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){args.Cancel=true;tick.Start();}
  };
  FormClosed+=delegate{tick.Dispose();dev.Dispose();};
  TryLoadMusic();
  Shown+=delegate{
   if(System.IO.File.Exists(state))RestoreOutputs();
   try{RestorePending();}catch{}
   // Pierwsze otwarcie po instalacji VB-CABLE: propozycja powrotu do zapisanych urządzeń.
   string snap=routing?null:OfferSnapshot();
   // Komunikat o głośności dopisywany do informacji o pominiętych urządzeniach, nie zamiast niej.
   string music=!musicLoaded?"Nie udało się odczytać zapisu głośności programu. Mikser ponowi próbę.":saved.Count>0?"Głośność programu sprzed awarii wróci, gdy program zagra przy otwartym mikserze.":null;
   // Ostrzeżenie o VB-CABLE dopisywane na końcu (po zmianie urządzeń liczone od nowa),
   // żeby komunikat o muzyce go nie usunął.
   if(!routing&&(music!=null||snap!=null))hint.Text=WithCable(string.Join(" ",new[]{skippedNote,snap,music}.Where(x=>x!=null)));
  };
 }
 // Nazwy procesów, które grają teraz dźwięk: sesja w stanie Active na dowolnym aktywnym
 // wyjściu (nie tylko na wybranych słuchawkach - przed Start program gra zwykle na głośniki).
 // null, gdy Windows nie podał listy wyjść: wtedy lista programów nie jest filtrowana.
 System.Collections.Generic.HashSet<string> Sounding(){
  var names=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
  MMDevice[] outs;
  try{outs=dev.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active).ToArray();}catch{return null;}
  foreach(var d in outs)using(d){
   try{
    var sessions=d.AudioSessionManager.Sessions;
    for(int i=0;i<sessions.Count;i++){
     try{
      var a=sessions[i];
      if((int)a.State!=1||a.GetProcessID==0)continue;// 1 = AudioSessionStateActive
      using(var p=Process.GetProcessById((int)a.GetProcessID))names.Add(p.ProcessName);
     }catch{}
    }
   }catch{}
  }
  return names;
 }
 // Filtr listy „Muzyka z”: zostaje program, który gra (nazwa procesu w sounding),
 // oraz źródło o pid keep (muzyka wybrana w trakcie pracy, chwilowo zatrzymana).
 // sounding == null: bez filtrowania.
 static bool Audible(string process,int pid,System.Collections.Generic.ICollection<string> sounding,int keep){
  return sounding==null||pid==keep||sounding.Contains(process);
 }
 void Programs(){
  var old=apps.SelectedItem as Source;apps.Items.Clear();
  var choices=new System.Collections.Generic.List<Source>();
  var sounding=Sounding();
  int keep=running&&old!=null?old.pid:0;
  foreach(var p in Process.GetProcesses())using(p){
   try{
    if(p.MainWindowHandle==IntPtr.Zero||p.Id==Process.GetCurrentProcess().Id)continue;
    var n=p.ProcessName;
    if(n.Equals("vmconnect",StringComparison.OrdinalIgnoreCase)||n.Equals("mstsc",StringComparison.OrdinalIgnoreCase)||n.StartsWith("Mikser")||new[]{"explorer","ShellExperienceHost","SystemSettings","ApplicationFrameHost","Mikser"}.Contains(n))continue;
    if(!Audible(n,p.Id,sounding,keep))continue;
    switch(n.ToLowerInvariant()){
     case "chrome":n="Google Chrome  •  YouTube";break;
     case "msedge":n="Microsoft Edge  •  YouTube";break;
     case "firefox":n="Firefox  •  YouTube";break;
     case "brave":n="Brave  •  YouTube";break;
    }
    choices.Add(new Source{pid=p.Id,name=n});
   }catch{}
  }
  foreach(var s in choices.OrderByDescending(x=>x.name.Contains("YouTube")||x.name.ToLower()=="spotify").ThenBy(x=>x.name)){
   if(choices.Count(x=>x.name==s.name)>1)s.name+="  ("+s.pid+")";
   apps.Items.Add(s);
  }
  apps.Items.Add(new Source{name="Bez dodawania muzyki"});
  if(running&&old!=null&&!choices.Any(x=>x.pid==old.pid)){apps.SelectedIndex=apps.Items.Count-1;return;}
  apps.SelectedItem=choices.FirstOrDefault(s=>old!=null&&s.pid==old.pid)??apps.Items.Cast<Source>().FirstOrDefault(s=>s.name.Contains("YouTube")||s.name.ToLower()=="spotify")??apps.Items[apps.Items.Count-1];
 }

 Label section,musicLabel;
 MMDevice cable,receiver;
 int quiet;
 bool routing;
 readonly string state=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"urzadzenia42.txt");
 string Default(int i){using(var d=dev.GetDefaultAudioEndpoint(DataFlow.Render,(Role)i))return d.ID;}
 CheckBox vm;
 Label vmState;
 string DefaultMic(int i){using(var d=dev.GetDefaultAudioEndpoint(DataFlow.Capture,(Role)i))return d.ID;}
 // Jak Default/DefaultMic, ale null, gdy Windows nie ma domyślnego urządzenia (E_NOTFOUND,
 // 0x80070490). Inny błąd odczytu nadal jest wyjątkiem, żeby nie pominąć roli po cichu.
 string DefaultOr(DataFlow flow,int i){
  try{using(var d=dev.GetDefaultAudioEndpoint(flow,(Role)i))return d.ID;}
  catch(System.Runtime.InteropServices.COMException e){if(e.ErrorCode==unchecked((int)0x80070490))return null;throw;}
 }
 string skippedNote;
 // Wybór urządzeń i trybu VM: plik ustawienia.txt obok programu, wiersze klucz=wartość
 // (mic, ears, mute = ID urządzenia albo puste; vm = 1/0). Brak pliku albo urządzenia, którego
 // już nie ma: domyślne wejście i wyjście Windows, nic nie wyciszane, tryb zwykły.
 readonly string settingsFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ustawienia.txt");
 static void Pick(ComboBox box,string id){
  foreach(var o in box.Items){var d=o as MMDevice;if(d!=null&&d.ID==id){box.SelectedItem=o;return;}}
 }
 void LoadSettings(){
  var s=new System.Collections.Generic.Dictionary<string,string>();
  try{
   if(File.Exists(settingsFile))foreach(var line in File.ReadAllLines(settingsFile)){
    int i=line.IndexOf('=');if(i>0)s[line.Substring(0,i).Trim()]=line.Substring(i+1).Trim();
   }
  }catch{s.Clear();}
  string v;
  Pick(mic,DefaultOrNull(DataFlow.Capture));
  Pick(ears,DefaultOrNull(DataFlow.Render));
  if(s.TryGetValue("mic",out v))Pick(mic,v);
  if(s.TryGetValue("ears",out v))Pick(ears,v);
  if(mic.SelectedItem==null&&mic.Items.Count>0)mic.SelectedIndex=0;
  if(ears.SelectedItem==null&&ears.Items.Count>0)ears.SelectedIndex=0;
  RebuildMuteList(s.TryGetValue("mute",out v)?v:null);
  vm.Checked=s.TryGetValue("vm",out v)&&v=="1";
 }
 static bool IsCable(MMDevice d){return d.FriendlyName.Contains("VB-Audio Virtual Cable");}
 // VB-CABLE jako domyślne wyjście Windows (zwykle zostaje tak po instalacji sterownika):
 // w głośnikach jest cisza, a Stop przywróciłby kabel. ID nieistniejące albo puste: false.
 bool CableId(string id){
  if(string.IsNullOrEmpty(id))return false;
  try{using(var d=dev.GetDevice(id))return IsCable(d);}catch{return false;}
 }
 // Wiersze 1-3 zapisu stanu (poprzednie wyjście, role 0-2): VB-CABLE zastępowany słuchawkami,
 // żeby Stop nie przywrócił kabla. Zwraca maskę podmienionych ról (bit i = rola i), 0 = nic.
 static int ReplaceCable(string[] old,string target,Func<string,bool> isCable){
  int mask=0;
  for(int i=0;i<3;i++)if(isCable(old[i])){old[i]=target;mask|=1<<i;}
  return mask;
 }
 // Role 0-1 (konsola, multimedia) to w Windows „domyślne urządzenie” (Ustawienia zmieniają
 // obie naraz), rola 2 - „urządzenie komunikacyjne”. Ciszę w głośnikach daje kabel w obu
 // rolach 0-1; kabel tylko w jednej z nich oznacza, że część dźwięku nie trafia do głośników.
 static string CableWhat(int mask){
  int main=mask&3;bool comm=(mask&4)!=0;
  string m=main==3?"domyślne wyjście":main==1?"domyślne wyjście konsoli (dźwięki systemu, gry)":main==2?"domyślne wyjście multimediów (muzyka, filmy)":null;
  return m==null?"wyjście do rozmów (urządzenie komunikacyjne)":comm?m+" i wyjście do rozmów":m;
 }
 // Skutek kabla w rolach 0-1 dla głośników; pusty, gdy kabel jest tylko w roli 2.
 static string CableEffect(int mask){
  int main=mask&3;
  return main==3?"W głośnikach nie słychać dźwięku.":main!=0?"Część dźwięku nie trafia do głośników.":"";
 }
 static string CableQuestion(int mask){
  string effect=CableEffect(mask);
  return "W Windows "+CableWhat(mask)+" to VB-CABLE (zwykle zostaje tak po instalacji sterownika)."+(effect==""?"":" "+effect)
   +"\n\nPo Stop "+CableWhat(mask)+" zostanie na wybranych słuchawkach, a nie wróci na VB-CABLE."+(mask==7?"":" Pozostałe role wrócą na poprzednie urządzenia.")+" Kontynuować?";
 }
 // Role, w których bieżące domyślne urządzenie Windows to VB-CABLE (maska jak w ReplaceCable).
 int CableMask(DataFlow flow){
  int mask=0;
  for(int i=0;i<3;i++){string id;try{id=DefaultOr(flow,i);}catch{id=null;}if(CableId(id))mask|=1<<i;}
  return mask;
 }
 int CableRoles(){return CableMask(DataFlow.Render);}
 int CableMicRoles(){return CableMask(DataFlow.Capture);}
 // Mikrofon: role 0-1 to „domyślne urządzenie”, rola 2 - „urządzenie komunikacyjne”.
 static string MicWhat(int mask){return (mask&3)!=0?"mikrofon":"mikrofon do rozmów";}
 // Nazwa ról z kablem w wyjściu (maska r) i mikrofonie (maska m); co najmniej jedna niezerowa.
 static string CableNames(int r,int m){return r!=0&&m!=0?CableWhat(r)+" oraz "+MicWhat(m):r!=0?CableWhat(r):MicWhat(m);}
 // Ostrzeżenie dopisywane do podpowiedzi; null, gdy żadna rola nie wskazuje VB-CABLE.
 // Ustawia fixable: przycisk Napraw ma czym zastąpić kabel (FixOutput, pole Mikrofon).
 bool fixable;
 string CableWarning(){
  int r=CableRoles(),m=CableMicRoles();
  fixable=r!=0&&FixOutput()!=null||m!=0&&mic.SelectedItem!=null;
  if(r==0&&m==0)return null;
  string effect=CableEffect(r);
  return "Uwaga: "+CableNames(r,m)+" Windows to VB-CABLE."+(effect==""?"":" "+effect)+(fixable?" Kliknij Napraw.":" Zmień to: Win+R, mmsys.cpl.");
 }
 // Wyjście, na które Napraw przełącza role z kablem: głośniki z „Wycisz przy Start”
 // (zwykłe wyjście użytkownika), a gdy tam nic - wybrane słuchawki.
 MMDevice FixOutput(){return Speakers()??ears.SelectedItem as MMDevice;}
 Button fix;
 // Okno Tak/Nie; testy podstawiają ask, żeby nie czekać na kliknięcie.
 Func<string,bool> ask=null;
 bool Ask(string text,string title){return ask!=null?ask(text):MessageBox.Show(this,text,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;}
 string DeviceName(string id){try{using(var d=dev.GetDevice(id))return d.FriendlyName;}catch{return id;}}
 // Ustawia urządzenie w jednej roli i sprawdza, czy Windows je przyjął. Rolę sprawdza ponownie
 // tuż przed zmianą: gdy przy otwartym pytaniu użytkownik sam zmienił urządzenie w Windows
 // (rola nie wskazuje już kabla), zostawia ją bez zmian.
 void SetRole(DataFlow flow,int role,string id){
  if(!CableId(DefaultOr(flow,role)))return;
  Route.Set(id,role);
  if(DefaultOr(flow,role)!=id)throw new Exception("Windows nie zmienił urządzenia: "+DeviceName(id)+".");
 }
 // Urządzenie, które można wpisać w rolę danego kierunku: obecne, aktywne, zgodne kierunkiem
 // (ID mikrofonu nie trafi do roli wyjścia) i nie VB-CABLE.
 bool Usable(string id,DataFlow flow){
  if(string.IsNullOrEmpty(id))return false;
  try{using(var d=dev.GetDevice(id))return d.State==DeviceState.Active&&d.DataFlow==flow&&!IsCable(d);}catch{return false;}
 }
 // Przycisk Napraw: role, w których jest teraz VB-CABLE, dostają FixOutput i wybrany mikrofon.
 // Pozostałe role bez zmian. Przed zmianą okno Tak/Nie z nazwami urządzeń.
 void FixCable(){
  try{
   int r=CableRoles(),m=CableMicRoles();
   var o=r!=0?FixOutput():null;var mi=m!=0?mic.SelectedItem as MMDevice:null;
   if(o==null)r=0;if(mi==null)m=0;
   if(r==0&&m==0){Ready();return;}
   string text="Ustawić w Windows:"+(r!=0?"\n• "+CableWhat(r)+": "+o.FriendlyName:"")+(m!=0?"\n• "+MicWhat(m)+": "+mi.FriendlyName:"")
    +"\n\nZmienione zostaną tylko role, w których jest teraz VB-CABLE. Inne wyjście wybierz w polu „Wycisz przy Start”, inny mikrofon w polu „Mikrofon”.";
   if(!Ask(text,"Napraw urządzenia Windows"))return;
   for(int i=0;i<3;i++){
    if((r&1<<i)!=0)SetRole(DataFlow.Render,i,o.ID);
    if((m&1<<i)!=0)SetRole(DataFlow.Capture,i,mi.ID);
   }
   Ready();hint.Text="Ustawiono urządzenia Windows. "+hint.Text;
  }catch(Exception e){Ready();MessageBox.Show(this,"Nie udało się zmienić urządzeń. "+e.Message,"Mikser stereo");}
 }
 // przed-vbcable.txt: domyślne wyjście (wiersze 1-3, role 0-2) i mikrofon (wiersze 4-6)
 // zapisane, gdy VB-CABLE nie był aktywny. Pusty wiersz: rola bez urządzenia.
 readonly string snapshotFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"przed-vbcable.txt");
 bool activeCable,cableOff,snapshotSaved;
 bool SaveSnapshot(){
  try{
   var lines=new string[6];
   for(int i=0;i<3;i++){lines[i]=DefaultOr(DataFlow.Render,i)??"";lines[3+i]=DefaultOr(DataFlow.Capture,i)??"";}
   if(lines.All(x=>x==""))return false;
   File.WriteAllLines(snapshotFile,lines);return true;
  }catch{return false;}
 }
 // Role do przywrócenia z zapisu: tylko te, w których jest teraz kabel (outMask, micMask),
 // i tylko na urządzenie przyjęte przez outOk (wiersze 1-3) albo micOk (wiersze 4-6).
 // Bity 0-2 wyjście, 3-5 mikrofon.
 static int RestorableRoles(string[] snap,int outMask,int micMask,Func<string,bool> outOk,Func<string,bool> micOk){
  int mask=0;
  for(int i=0;i<3;i++){
   if((outMask&1<<i)!=0&&outOk(snap[i]))mask|=1<<i;
   if((micMask&1<<i)!=0&&micOk(snap[3+i]))mask|=8<<i;
  }
  return mask;
 }
 // Pierwsze otwarcie z aktywnym VB-CABLE i zapisem: pytanie o powrót do zapisanych urządzeń.
 // Zapis jest usuwany po pytaniu (Tak lub Nie) i bez pytania, gdy nie ma czego przywrócić.
 // Zwraca komunikat do podpowiedzi albo null, gdy nie pytał.
 string OfferSnapshot(){
  if(!activeCable||!File.Exists(snapshotFile))return null;
  try{
   var snap=File.ReadAllLines(snapshotFile);
   if(snap.Length!=6)return null;
   int r=CableRoles(),m=CableMicRoles();
   int plan=RestorableRoles(snap,r,m,id=>Usable(id,DataFlow.Render),id=>Usable(id,DataFlow.Capture));
   if(plan==0)return null;
   Func<int,string> names=k=>string.Join(", ",Enumerable.Range(k,3).Where(i=>(plan&1<<i)!=0).Select(i=>DeviceName(snap[i])).Distinct());
   string text="Po instalacji VB-CABLE Windows ustawił kabel jako "+CableNames(r,m)+".\n\nPrzywrócić urządzenia sprzed instalacji?"
    +((plan&7)!=0?"\n• wyjście: "+names(0):"")+((plan&56)!=0?"\n• mikrofon: "+names(3):"")
    +"\n\nZmienione zostaną tylko role, w których jest teraz VB-CABLE.";
   if(!Ask(text,"Urządzenia sprzed instalacji VB-CABLE"))return "Urządzeń sprzed instalacji VB-CABLE nie przywrócono.";
   for(int i=0;i<3;i++){
    if((plan&1<<i)!=0)SetRole(DataFlow.Render,i,snap[i]);
    if((plan&8<<i)!=0)SetRole(DataFlow.Capture,i,snap[3+i]);
   }
   return "Przywrócono urządzenia sprzed instalacji VB-CABLE.";
  }catch(Exception e){return "Nie udało się przywrócić urządzeń sprzed instalacji VB-CABLE. "+e.Message;}
  finally{try{File.Delete(snapshotFile);}catch{}}
 }
 // Komunikat, gdy brakuje VB-CABLE albo jednej z jego stron (Ready).
 string NoCableText(){return NoCableText(cableOff,activeCable,snapshotSaved);}
 static string NoCableText(bool cableOff,bool activeCable,bool snapshotSaved){
  if(cableOff)return (activeCable?"Część VB-CABLE jest wyłączona w Windows.":"VB-CABLE jest wyłączony w Windows.")+" Włącz CABLE Input i CABLE Output (Win+R, mmsys.cpl) i otwórz mikser ponownie.";
  if(!activeCable&&snapshotSaved)return "Brak VB-CABLE. Zapisano obecne wyjście i mikrofon Windows. Zainstaluj VB-CABLE (README.txt, punkt 3), uruchom ponownie Windows i otwórz mikser: zaproponuje ich przywrócenie.";
  return "Brak VB-CABLE. Uruchom ponownie Windows i otwórz mikser.";
 }
 // Maska ról, w których zapis stanu (wiersze 1-3) wskazuje wybrane słuchawki (wiersz 6).
 static int KeptRoles(string[] old){
  int mask=0;
  for(int i=0;i<3;i++)if(old[i]==old[5])mask|=1<<i;
  return mask;
 }
 string WithCable(string text){var w=CableWarning();return w==null?text:(text==""?w:text+" "+w);}
 MMDevice[] outputChoices=new MMDevice[0];
 // „Wycisz przy Start”: „(nic nie wyciszaj)” i wyjścia oprócz VB-CABLE i wybranych słuchawek.
 // Gdy poprzedni wybór to teraz słuchawki albo go nie ma: „(nic nie wyciszaj)”.
 void RebuildMuteList(string keepId){
  var hp=ears.SelectedItem as MMDevice;
  muteList.Items.Clear();muteList.Items.Add(NoMute);
  foreach(var x in outputChoices)if(hp==null||x.ID!=hp.ID)muteList.Items.Add(x);
  muteList.SelectedIndex=0;
  if(!string.IsNullOrEmpty(keepId))Pick(muteList,keepId);
 }
 string DefaultOrNull(DataFlow flow){try{return DefaultOr(flow,1);}catch{return null;}}
 void SaveSettings(){
  try{
   var m=mic.SelectedItem as MMDevice;var e=ears.SelectedItem as MMDevice;var sp=Speakers();
   File.WriteAllLines(settingsFile,new[]{"mic="+(m==null?"":m.ID),"ears="+(e==null?"":e.ID),"mute="+(sp==null?"":sp.ID),"vm="+(vm.Checked?"1":"0")});
  }catch{}
 }
 // Czy urządzenie o tym ID istnieje i jest aktywne (podłączone, włączone).
 bool Present(string id){
  if(string.IsNullOrEmpty(id))return false;
  try{using(var d=dev.GetDevice(id))return d.State==DeviceState.Active;}catch{return false;}
 }
 bool IsVM(){
  for(int i=0;i<3;i++)if(DefaultMic(i)!=receiver.ID)return false;
  return true;
 }
 bool UsingEndpoint(string id){
  try{
   using(var d=dev.GetDevice(id)){
    var sessions=d.AudioSessionManager.Sessions;
    for(int i=0;i<sessions.Count;i++){
     var a=sessions[i];
     if((int)a.State!=1||a.GetProcessID==0)continue;
     using(var p=Process.GetProcessById((int)a.GetProcessID))
      if(p.ProcessName.Equals("vmconnect",StringComparison.OrdinalIgnoreCase)||p.ProcessName.Equals("mstsc",StringComparison.OrdinalIgnoreCase))return true;
    }
   }
  }catch{}
  return false;
 }
 void VMInfo(){
  if(!vm.Checked){vmState.Text="Tryb zwykły. W komunikatorze wybierz CABLE Output jako mikrofon.";return;}
  if(!IsVM())throw new Exception("Windows zmienił wejście mikrofonu. Sprawdź CABLE Output i ponów Start.");
  bool bypass=mic.Items.Cast<MMDevice>().Any(x=>UsingEndpoint(x.ID));
  vmState.ForeColor=bypass?Color.LightSalmon:soft;
  if(bypass){vmState.Text="VM używa mikrofonu bezpośrednio. Suwak jej nie reguluje. Połącz się ponownie z VM po kliknięciu Start.";return;}
  vmState.Text=UsingEndpoint(receiver.ID)?"Połączenie zdalne korzysta z CABLE Output. W VM pozostaw Zdalne audio.":"CABLE Output jest domyślny. Jeśli VM nie odbiera głosu, połącz się z nią ponownie po kliknięciu Start.";
 }
 void CheckSpeakers(string id,bool wasMuted){
  for(int n=0;n<4;n++){
   using(var speakers=dev.GetDevice(id)){
    if(speakers.AudioEndpointVolume.Mute!=wasMuted)speakers.AudioEndpointVolume.Mute=wasMuted;
   }
   System.Threading.Thread.Sleep(120+100*n);
   using(var speakers=dev.GetDevice(id)){
    if(speakers.AudioEndpointVolume.Mute==wasMuted && n>=1)return;
   }
  }
  throw new Exception("Windows nie przywrócił wyciszenia głośników.");
 }
 void SwitchOutputs(){
  if(System.IO.File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"wyjscia.txt")))throw new Exception("Poprzednia wersja nie przywróciła ustawień. Otwórz ją i kliknij Stop.");
  if(System.IO.File.Exists(state))throw new Exception("Najpierw przywróć poprzednie wyjścia przyciskiem Stop.");
  string target=((MMDevice)ears.SelectedItem).ID;
  // Wiersz 4 (ID wyciszanych głośników) jest pusty przy „(nic nie wyciszaj)”.
  var sp=Speakers();
  string[] old={Default(0),Default(1),Default(2),sp==null?"":sp.ID,sp!=null&&sp.AudioEndpointVolume.Mute?"1":"0",target,DefaultMic(0),DefaultMic(1),DefaultMic(2),vm.Checked?receiver.ID:""};
  // Pytanie przed zapisem stanu: „Nie” przerywa Start, zanim cokolwiek zmieni się w Windows.
  int cableMask=ReplaceCable(old,target,CableId);
  if(cableMask!=0&&MessageBox.Show(this,CableQuestion(cableMask),"VB-CABLE jako wyjście Windows",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)
   throw new Exception("Wybierz głośniki lub słuchawki jako "+CableWhat(cableMask)+" (Win+R, mmsys.cpl) i kliknij Start.");
  if(sp!=null&&old[1]==sp.ID&&old[4]=="1"&&MessageBox.Show(this,"Wybrane głośniki są już wyciszone. Po Stop pozostaną wyciszone. Kontynuować?","Wyciszone głośniki",MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)
   throw new Exception("Przed Start odcisz głośniki w Windows.");
  System.IO.File.WriteAllLines(state,old);
  routing=true;vm.Enabled=false;
  if(sp!=null)sp.AudioEndpointVolume.Mute=true;
  for(int i=0;i<3;i++)if(Default(i)!=target)Route.Set(target,i);
  for(int i=0;i<3;i++)if(Default(i)!=target)throw new Exception("Nie udało się przełączyć dźwięku na słuchawki.");
 }
 void SwitchMic(){
  if(vm.Checked){
   for(int i=0;i<3;i++)if(DefaultMic(i)!=receiver.ID)Route.Set(receiver.ID,i);
  }
  VMInfo();
 }
 void RestoreOutputs(){
  skippedNote=null;
  if(!System.IO.File.Exists(state)){routing=false;return;}
  try{
   var old=System.IO.File.ReadAllLines(state);
   if(old.Length!=10)throw new Exception("Niepoprawny zapis urządzeń.");
   // Urządzenie, którego już nie ma (np. rozłączone słuchawki Bluetooth), jest pomijane,
   // żeby nie blokować Stop i kolejnego Start. Obecne urządzenie, którego Windows nie przełączył,
   // nadal daje błąd i "Ponów Stop".
   Exception problem=null;
   var skipped=new System.Collections.Generic.List<string>();
   if(old[9]!="")for(int i=0;i<3;i++){
    try{
     if(DefaultOr(DataFlow.Capture,i)==old[9]&&old[6+i]!=old[9]){
      Route.Set(old[6+i],i);
      if(DefaultOr(DataFlow.Capture,i)!=old[6+i])throw new Exception("Sprawdź poprzedni mikrofon.");
     }
    }catch(Exception err){if(Present(old[6+i]))problem=err;else if(!skipped.Contains("poprzedni mikrofon"))skipped.Add("poprzedni mikrofon");}
   }
   for(int i=0;i<3;i++){
    try{
     string now=DefaultOr(DataFlow.Render,i);
     if((now==old[5]||old[9]!="")&&now!=old[i])Route.Set(old[i],i);
    }catch(Exception err){if(Present(old[i]))problem=err;else if(!skipped.Contains("poprzednie wyjście"))skipped.Add("poprzednie wyjście");}
   }
   // Pusty wiersz 4: przy Start nic nie było wyciszane, więc nie ma czego przywracać.
   if(old[3]!=""){
    try{CheckSpeakers(old[3],old[4]=="1");}
    catch{if(Present(old[3]))throw;skipped.Add("wyciszane głośniki");}
   }
   if(old[9]!=""&&Present(old[1])&&DefaultOr(DataFlow.Render,1)!=old[1])throw new Exception("Nie przywrócono wyjścia multimediów.");
   if(problem!=null)throw problem;
   System.IO.File.Delete(state);routing=false;vm.Enabled=testMic.Enabled=true;
   if(skipped.Count>0)hint.Text=skippedNote="Nie znaleziono: "+string.Join(", ",skipped)+". Wybierz je ręcznie w Dźwięk Windows. Pozostałe ustawienia przywrócono.";
   else if(old[3]!=""&&old[1]==old[3])hint.Text=old[4]=="1"?"Głośniki były wyciszone przed Start i pozostały wyciszone.":"Przywrócono głośniki. Wyciszenie wyłączone.";
   // Słuchawki w wierszach 1-3: tak było przed Start albo rola miała VB-CABLE (ReplaceCable).
   // Komunikat nazywa te role tak samo jak pytanie przy Start (CableWhat).
   else if(KeptRoles(old)!=0)hint.Text="Przywrócono ustawienia. Na słuchawkach zostaje: "+CableWhat(KeptRoles(old))+".";
   else hint.Text="Przywrócono poprzednie urządzenia.";
   // Stan zapisany przed tą wersją mógł przywrócić VB-CABLE.
   hint.Text=WithCable(hint.Text);
  }catch(Exception e){
   routing=true;vm.Enabled=testMic.Enabled=false;status.Text="Sprawdź urządzenia";start.Text="Ponów Stop";
   hint.Text="Sprawdź urządzenia audio i kliknij Ponów Stop. "+e.Message;
  }
 }
 void Ready(){
  vmState.Text=vm.Checked?"Słuchawki pozostają aktywne do Stop. Aplikacje z domyślnym mikrofonem mogą odbierać głos i muzykę.":"Tryb zwykły. Domyślny mikrofon pozostanie bez zmian.";
  status.Text="Gotowy";status.ForeColor=mint;
  hint.Text="Start przełączy dźwięk na słuchawki"+(Speakers()!=null?" i wyciszy wybrane głośniki":"")+". Stop lub zamknięcie okna przywróci ustawienia Windows.";
  // Ostrzeżenie o VB-CABLE zastępuje zwykłą podpowiedź, a do „Brak VB-CABLE” jest dopisywane
  // (np. aktywny tylko wariant 16-kanałowy jako domyślne wyjście).
  string w=CableWarning();
  if(w!=null)hint.Text=w;
  if(cable==null||receiver==null)hint.Text=WithCable(NoCableText());
 }
 int MusicPid(int pid){
  if(pid==0)return 0;
  string name;
  using(var p=Process.GetProcessById(pid))name=p.ProcessName;
  var sessions=((MMDevice)ears.SelectedItem).AudioSessionManager.Sessions;
  for(int i=0;i<sessions.Count;i++){
   try{
    var a=sessions[i];
    if((int)a.State!=1||a.GetProcessID==0)continue;
    using(var p=Process.GetProcessById((int)a.GetProcessID))if(p.ProcessName==name)return p.Id;
   }catch{}
  }
  return pid;
 }

 void Gains(){
  micMute.Text=mutedMic?"Włącz mikrofon":"Wycisz mikrofon";
  micMute.BackColor=mutedMic?Color.FromArgb(147,66,61):panel;
  if(voice!=null){voice.gain=mutedMic?0:volume[0].Value;
   if(voice.gain==0){held=0;peak[0].Value=0;voice.sent=0;}
   ApplyMusic(false);
   if(running)try{UpdateSend();}catch(Exception ex){PauseMix(ex);}}
  mute.Text=silent?"Wznów muzykę":"Wycisz muzykę";
  mute.BackColor=silent?Color.FromArgb(147,66,61):panel;
 }
 Button testMic;
 bool checking;
 int micQuiet;
 volatile float raw;
 int held;
 static int Meter(float x){
  return x<=0.000316f?0:Math.Min(100,(int)((70+20*Math.Log10(x))*100/70));
 }
 void OpenMic(MMDevice d, Feed feed){
  if(d==null)throw new Exception("Wybierz mikrofon.");
  if(d.AudioEndpointVolume.Mute||d.AudioEndpointVolume.MasterVolumeLevelScalar<0.001f)throw new Exception("Mikrofon jest wyciszony w Windows. Sprawdź ustawienia wejścia.");
  raw=0;held=micQuiet=0;
  input=new WasapiCapture(d,true,30);
  // Dowolny format mikrofonu przeliczany na 48 kHz stereo float (MicFormat, Audio43.cs).
  var conv=new MicFormat(input.WaveFormat);
  input.DataAvailable+=(s,a)=>{
   int n=conv.Convert(a.Buffer,a.BytesRecorded);
   raw=Math.Max(raw,conv.Peak);
   if(feed!=null&&n>0)feed.Push(new WaveInEventArgs(conv.Data,n));
  };
 }
 void TestMic(){
  try{
   checking=true;OpenMic((MMDevice)mic.SelectedItem,null);
   input.StartRecording();mic.Enabled=false;testMic.Text="Zakończ test";start.Text="Stop";
   status.Text="Test mikrofonu";status.ForeColor=mint;section.Text="POZIOM MIKROFONU   /   BEZ TRANSMISJI";
   hint.Text="Powiedz kilka słów. Test nie wysyła głosu do słuchawek ani do rozmowy. Po teście kliknij Zakończ test.";
  }catch(Exception e){Fail(e);}
 }
 void MeterMic(){
  float x=raw;raw=0;
  float sent=checking?x:voice.sent;
  if(!checking){voice.sent=0;if(voice.gain==0)sent=0;}
  held=Math.Max(Meter(sent),held-8);peak[0].Value=held;
  if(x==0)micQuiet++;else micQuiet=0;
  if(!checking&&mutedMic)hint.Text="Głos wyciszony w mikserze. Muzyka jest regulowana osobno.";
  else if(micQuiet>30)hint.Text="Mikrofon zwraca ciszę. Sprawdź przycisk wyciszenia na mikrofonie albo kliknij Stop i wybierz inny mikrofon.";
  else if(checking&&held>0)hint.Text="Wykryto sygnał wejściowy. Sprawdź, czy pasek rośnie podczas mówienia. Kliknij Zakończ test, potem Start.";
  else if(!checking&&volume[0].Value==0)hint.Text="Suwak głosu jest na zerze. Zwiększ go, aby wysyłać głos.";
  else if(!checking&&held>0&&quiet<=40)hint.Text="Sygnał mikrofonu jest obecny. Suwak muzyki działa w słuchawkach i w VM.";
 }
 void BeginMix(){
  try{
   if(cable==null||receiver==null)
    throw new Exception("Nie znaleziono VB-CABLE. Zainstaluj sterownik (instrukcja w README.txt) i uruchom ponownie Windows.");
   if(mic.SelectedItem==null||ears.SelectedItem==null)
    throw new Exception("Wybierz mikrofon i słuchawki.");
   if(Speakers()!=null&&Speakers().ID==((MMDevice)ears.SelectedItem).ID)
    throw new Exception("Słuchawki i wyciszane głośniki to to samo urządzenie. W polu „Wycisz przy Start” wybierz inne urządzenie albo „"+NoMute+"”.");
   if(cable.AudioEndpointVolume.Mute||receiver.AudioEndpointVolume.Mute)
    throw new Exception("W Windows wyłącz wyciszenie CABLE Input i CABLE Output.");
   var d=(MMDevice)mic.SelectedItem;
   // Format sprawdzany przed przełączeniem urządzeń, żeby nieobsługiwany mikrofon niczego nie zmieniał.
   using(var ac=d.AudioClient)new MicFormat(ac.MixFormat);
   quiet=0;voice=new Feed{buffered=true};song=new Feed{buffered=true};Gains();
   SwitchOutputs();
   ChangeMusic();
   OpenMic(d,voice);testMic.Enabled=false;
   StartMeter();
   input.StartRecording();SwitchMic();running=true;UpdateSend();
   mic.Enabled=ears.Enabled=muteList.Enabled=false;
   start.Text="Stop";start.BackColor=Color.LightSalmon;
   hint.Text=(Speakers()!=null?"Wybrane głośniki są wyciszone. ":"")+"Suwak muzyki działa w słuchawkach i w rozmowie.";
  }catch(Exception e){Fail(e);}
 }
 readonly System.Collections.Generic.Dictionary<string, SavedSession> levels=new System.Collections.Generic.Dictionary<string,SavedSession>();
 class SavedSession {
  public AudioSessionControl handle;
  public float original;
  public bool muted;
  public string group;
 }
 string sourceName;
 bool linked;
 // Oryginalna głośność i wyciszenie grup sesji (GetSessionIdentifier), które mikser zmienił
 // albo które czekają na przywrócenie po awarii. Kopia w pliku musicState, zapisywana
 // PRZED zmianą głośności w Windows.
 class Level {
  public float original;
  public bool muted;
 }
 readonly System.Collections.Generic.Dictionary<string,Level> saved=new System.Collections.Generic.Dictionary<string,Level>();
 readonly string musicState=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"muzyka42.txt");
 int pendingTicks;
 // musicLoaded: plik odczytany (albo go nie ma). Dopóki false, mikser nie przejmuje sesji
 // i nie nadpisuje pliku, żeby nie zgubić zapisu sprzed awarii. musicDirty: ostatni zapis
 // się nie udał; Poll go ponawia.
 bool musicLoaded,musicDirty;
 void LoadMusic(){
  var read=new System.Collections.Generic.Dictionary<string,Level>();
  if(File.Exists(musicState))foreach(var line in File.ReadAllLines(musicState)){
   var f=line.Split('\t');float v;
   if(f.Length!=3||f[0]==""||(f[2]!="0"&&f[2]!="1"))continue;
   if(!float.TryParse(f[1],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||float.IsNaN(v)||v<0||v>1)continue;
   read[f[0]]=new Level{original=v,muted=f[2]=="1"};
  }
  saved.Clear();
  foreach(var p in read)saved[p.Key]=p.Value;
  musicLoaded=true;
 }
 void TryLoadMusic(){try{LoadMusic();}catch{musicLoaded=false;}}
 bool WriteMusic(){
  if(!musicLoaded)return false;
  try{
   if(saved.Count==0){if(File.Exists(musicState))File.Delete(musicState);}
   else{
    var lines=saved.Select(p=>p.Key+"\t"+p.Value.original.ToString("R",CultureInfo.InvariantCulture)+"\t"+(p.Value.muted?"1":"0")).ToArray();
    string tmp=musicState+".tmp";
    File.WriteAllLines(tmp,lines);
    if(File.Exists(musicState))File.Replace(tmp,musicState,null);else File.Move(tmp,musicState);
   }
   musicDirty=false;return true;
  }catch{musicDirty=true;return false;}
 }
 // Przywraca grupy z pliku, których mikser teraz nie kontroluje (np. po awarii),
 // na wszystkich aktywnych wyjściach. Grupa bez żywej sesji czeka na kolejne wywołanie.
 void RestorePending(){
  var waiting=saved.Keys.Where(g=>!levels.Values.Any(x=>x.group==g)).ToList();
  if(waiting.Count==0)return;
  // Grupa wychodzi z pliku tylko wtedy, gdy co najmniej jedna sesja się udała i żadna nie
  // rzuciła błędu; inaczej czeka na kolejne wywołanie.
  var done=new System.Collections.Generic.HashSet<string>();
  var failed=new System.Collections.Generic.HashSet<string>();
  foreach(var d in dev.EnumerateAudioEndPoints(DataFlow.Render,DeviceState.Active))using(d){
   try{
    var sessions=d.AudioSessionManager.Sessions;
    if(sessions!=null)for(int i=0;i<sessions.Count;i++){
     var a=sessions[i];string g=null;
     try{
      if((int)a.State==2)continue;
      g=a.GetSessionIdentifier;
      if(!waiting.Contains(g)||a.SimpleAudioVolume==null)continue;
      var v=a.SimpleAudioVolume;
      v.Volume=saved[g].original;v.Mute=saved[g].muted;
      done.Add(g);
     }catch{if(g!=null&&waiting.Contains(g))failed.Add(g);}finally{a.Dispose();}
    }
   }catch{}
  }
  bool changed=false;
  foreach(var g in done)if(!failed.Contains(g)&&saved.Remove(g))changed=true;
  if(changed)WriteMusic();
 }
 void RestoreMusic(){
  // Grupa, której nie udało się przywrócić albo której sesja już wygasła (proces zamknięty),
  // zostaje w pliku i wróci przez RestorePending, gdy program znów otworzy dźwięk.
  var failed=new System.Collections.Generic.HashSet<string>();
  foreach(var item in levels.Values){
   try{
    if((int)item.handle.State==2)failed.Add(item.group);
    var v=item.handle.SimpleAudioVolume;
    v.Volume=item.original;v.Mute=item.muted;
   }catch{failed.Add(item.group);}
   try{item.handle.Dispose();}catch{}
  }
  bool changed=false;
  foreach(var item in levels.Values)if(!failed.Contains(item.group)&&saved.Remove(item.group))changed=true;
  levels.Clear();linked=false;sourceName=null;
  if(changed)WriteMusic();
 }
 void ApplyMusic(bool scan){
  if(song==null)return;
  bool off=silent||volume[1].Value==0;
  if(off){song.gain=0;song.level=0;peak[1].Value=0;}
  if(scan&&sourceName!=null&&musicLoaded){
   try{
    using(var d=dev.GetDevice(((MMDevice)ears.SelectedItem).ID)){
     var sessions=d.AudioSessionManager.Sessions;
     if(sessions!=null)for(int i=0;i<sessions.Count;i++){
      var a=sessions[i];
      try{
       if(a.GetProcessID==0||(int)a.State!=1||a.SimpleAudioVolume==null)continue;
       using(var p=Process.GetProcessById((int)a.GetProcessID))
        if(!string.Equals(p.ProcessName,sourceName,StringComparison.OrdinalIgnoreCase))continue;
       string id=a.GetSessionInstanceIdentifier;
       if(levels.ContainsKey(id))continue;
       var v=a.SimpleAudioVolume;
       string group=a.GetSessionIdentifier;
       // Wartość z pliku (inna sesja tej grupy albo zapis sprzed awarii) ma pierwszeństwo:
       // bieżąca głośność może być już obniżona przez mikser.
       Level keep;
       if(!saved.TryGetValue(group,out keep)){
        keep=new Level{original=v.Volume,muted=v.Mute};
        saved[group]=keep;
        if(!WriteMusic()){saved.Remove(group);continue;}
       }
       levels[id]=new SavedSession{handle=a,group=group,original=keep.original,muted=keep.muted};
       a=null;
      }catch{}finally{if(a!=null)a.Dispose();}
     }
    }
   }catch{}
  }
  linked=false;
  foreach(var item in levels.Values){
   try{
    var v=item.handle.SimpleAudioVolume;
    float target=item.original*(float)Math.Sqrt(volume[1].Value/100.0);
    if(off&&!v.Mute)v.Mute=true;
    if(Math.Abs(v.Volume-target)>0.0001f)v.Volume=target;
    if(!off&&v.Mute!=item.muted)v.Mute=item.muted;
    if((int)item.handle.State==1)linked=true;
   }catch{}
  }
  song.gain=off?0:(linked?100:volume[1].Value);
 }
 void DropMusic(){
  if(song!=null)song.gain=0;
  if(capture!=null)capture.Dispose();
  if(selected!=null)selected.Dispose();
  capture=null;selected=null;quiet=0;RestoreMusic();
  if(song!=null)song.Clear();
  peak[1].Value=0;
 }
 void ChangeMusic(){
  DropMusic();
  try{
   int pid=MusicPid(((Source)apps.SelectedItem).pid);
   if(pid!=0){selected=Process.GetProcessById(pid);sourceName=selected.ProcessName;ApplyMusic(true);capture=new AppSound(pid,song);}
  }catch{DropMusic();apps.SelectedIndex=apps.Items.Count-1;}
  if(running)try{UpdateSend();}catch(Exception ex){PauseMix(ex);}
 }
 void StartMeter(){
  packets=0;cablePeak=0;silentTicks=0;
  try{
   checkCable=new WasapiCapture(receiver,true,50);
   // Pomiar działa przy każdym formacie CABLE Output (16/24/32 bity), nie tylko przy float.
   var conv=new MicFormat(checkCable.WaveFormat);
   checkCable.DataAvailable+=(s,a)=>{
    conv.Convert(a.Buffer,a.BytesRecorded);
    cablePeak=Math.Max(cablePeak,conv.Peak);packets++;
   };
   checkCable.StartRecording();
  }catch{if(checkCable!=null)checkCable.Dispose();checkCable=null;}
 }
 void UpdateSend(){
  if(!running)return;
  bool off=voice.gain==0&&(capture==null||song.gain==0);
  if(off){
   if(output!=null){var prior=output;output=null;prior.Dispose();silentTicks=0;}
   status.Text="Wysyłanie wył.";status.ForeColor=Color.LightSalmon;
  }else if(output==null){
   voice.Clear();song.Clear();silentTicks=0;
   output=new WasapiOut(cable,AudioClientShareMode.Shared,true,60);
   output.Init(new NAudio.Wave.SampleProviders.SampleToWaveProvider16(new Bus(voice,song)));
   output.Play();
   status.Text=vm.Checked?"Aktywny  •  VM":"Aktywny";status.ForeColor=mint;
  }
 }
 void CheckLevel(){
  float p=cablePeak;cablePeak=0;
  if(output==null)silentTicks++;else silentTicks=0;
  cableInfo.ForeColor=mint;
  if(checkCable==null||checkCable.CaptureState==CaptureState.Stopped||packets==0){cableInfo.Text="CABLE Output   •   brak pomiaru";return;}
  if(p<0.00004f)cableInfo.Text="CABLE Output   •   cisza";
  else{
   cableInfo.Text="CABLE Output   •   "+(20*Math.Log10(p)).ToString("F1")+" dBFS";
   if(silentTicks>6){cableInfo.ForeColor=Color.LightSalmon;cableInfo.Text+="   •   sygnał mimo odłączenia miksera";}
  }
 }
 void KeepHeadphones(){
  var sp=Speakers();
  if(sp!=null&&!sp.AudioEndpointVolume.Mute)sp.AudioEndpointVolume.Mute=true;
  var hp=(MMDevice)ears.SelectedItem;
  if(hp.State!=DeviceState.Active)throw new Exception("Słuchawki odłączone.");
  for(int i=0;i<3;i++)if(Default(i)!=hp.ID)Route.Set(hp.ID,i);
 }
 string note;
 int noteTicks;
 void PauseMix(Exception e){
  paused=true;
  ReleaseAudio();
  apps.Enabled=refresh.Enabled=false;
  status.Text="Wstrzymano";status.ForeColor=Color.LightSalmon;
  // Wzmianka o wyciszeniu tylko wtedy, gdy mikser faktycznie wycisza głośniki.
  hint.Text=e.Message+(Speakers()!=null?" Wybrane głośniki pozostają wyciszone.":"")+" Kliknij Stop, aby przywrócić urządzenia.";
  vmState.Text="Transmisja wstrzymana. Po usunięciu problemu kliknij Stop i Start.";
 }
 void Poll(){
  bool show=fixable&&!running&&!checking&&!routing;
  if(fix.Visible!=show){fix.Visible=show;hint.Width=show?470:582;}
  if(++pendingTicks%5==0){
   if(!musicLoaded)TryLoadMusic();
   if(musicDirty)WriteMusic();
   if(saved.Count>0)try{RestorePending();}catch{}
  }
  if(paused){if(++count%5==0)try{KeepHeadphones();}catch{}return;}
  if(checking){
   if(input==null||input.CaptureState==CaptureState.Stopped){Fail(new Exception("Mikrofon przestał odpowiadać."));return;}
   MeterMic();return;
  }
  if(!running)return;
  try{
   count++;
   if(count%5==0&&sourceName!=null)ApplyMusic(true);
   if(vm.Checked&&count%4==0)KeepHeadphones();
   if(count%12==0)VMInfo();
   if((capture!=null&&capture.failure!=null)||(selected!=null&&selected.HasExited)){
    // Błąd przechwytywania (np. Windows bez obsługi przechwytywania procesu) to co innego niż
    // zamknięty program; komunikat odróżnia oba przypadki.
    var failure=capture!=null?capture.failure:null;
    bool exited=selected!=null&&selected.HasExited;
    DropMusic();apps.SelectedIndex=apps.Items.Count-1;
    note=failure!=null&&!exited
     ?"Windows nie pozwolił pobrać dźwięku programu ("+failure.Message+"). Pobieranie dźwięku programu wymaga Windows 11; na Windows 10 działa nie zawsze. Mikrofon i słuchawki nadal działają."
     :"Źródło muzyki zniknęło. Wybierz inny program. Mikrofon i słuchawki nadal działają.";
    noteTicks=60;
   }
   UpdateSend();CheckLevel();
   if(input.CaptureState==CaptureState.Stopped||(output!=null&&output.PlaybackState==PlaybackState.Stopped))throw new Exception("Przerwano połączenie audio.");
   if(song.level>0){if(quiet>40)hint.Text="Muzyka dociera do miksera.";quiet=0;}else quiet++;
   if(quiet>40&&capture!=null&&!silent&&volume[1].Value>0)hint.Text="Brak sygnału muzyki. W Mikserze Windows sprawdź, czy program odtwarza na wyjściu domyślnym. Włącz muzykę i ponów Start.";
   MeterMic();
   if(sourceName!=null&&!linked)hint.Text="Czekam na dźwięk programu w słuchawkach. W Mikserze Windows ustaw dla niego wyjście domyślne.";
   else if(sourceName!=null&&(silent||volume[1].Value==0))hint.Text="Muzyka wyciszona w słuchawkach i w rozmowie.";
   if(output==null)hint.Text="Mikser nie wysyła dźwięku do VB-CABLE. Słuchawki pozostają aktywne.";
   peak[1].Value=Math.Min(100,song.level*4);voice.level=song.level=0;
   // Ważny komunikat o muzyce zostaje na ekranie ok. 5 s, zamiast znikać pod bieżącymi podpowiedziami.
   if(noteTicks>0){noteTicks--;hint.Text=note;}
  }catch(Exception e){if(vm.Checked&&routing)PauseMix(e);else Fail(e);}
 }
 void Fail(Exception e){Stop();MessageBox.Show(this,e.Message,"Mikser stereo");}
 void ReleaseAudio(){
  running=false;
  foreach(var item in new IDisposable[]{output,input,capture,selected,checkCable})if(item!=null)try{item.Dispose();}catch{}
  output=null;input=null;capture=null;selected=null;checkCable=null;
  cableInfo.Text="CABLE Output   •   pomiar po starcie";
  RestoreMusic();voice=null;song=null;
  peak[0].Value=peak[1].Value=0;
 }
 void Stop(){
  paused=false;noteTicks=0;ReleaseAudio();vmState.ForeColor=soft;
  checking=false;testMic.Enabled=true;testMic.Text="Test mikrofonu";
  section.Text="GŁOS DO ROZMOWY   /   MUZYKA W SŁUCHAWKACH I VM";
  start.Text="Start";start.BackColor=mint;Ready();
  mic.Enabled=ears.Enabled=muteList.Enabled=apps.Enabled=refresh.Enabled=true;
  peak[0].Value=peak[1].Value=0;
  if(routing)RestoreOutputs();
 }
 internal static void Main(){
  Application.EnableVisualStyles();
  bool first;
  using(var guard=new System.Threading.Mutex(true,"Local\\MikserAudioVBCable",out first)){
   if(!first){MessageBox.Show("Mikser jest już otwarty.");return;}
   try{using(var app=new Easy())Application.Run(app);}catch(Exception ex){MessageBox.Show(ex.Message,"Mikser stereo");}
  }
 }
}













