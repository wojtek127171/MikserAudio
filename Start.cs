using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: AssemblyTitle("Mikser Audio")]
[assembly: AssemblyProduct("Mikser Audio")]
[assembly: AssemblyDescription("Mikser głosu i muzyki dla VB-CABLE")]
[assembly: AssemblyCompany("Voodoo_DWA")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Voodoo_DWA")]
[assembly: AssemblyVersion("4.7.1.0")]
[assembly: AssemblyFileVersion("4.7.1.0")]

// Punkt wejścia programu. Biblioteki NAudio są wbudowane w EXE jako zasoby (BudujLatwy46.ps1)
// i ładowane z pamięci, gdy Windows nie znajdzie ich obok programu. Ta klasa nie może używać
// żadnego typu NAudio: resolver musi działać, zanim .NET spróbuje wczytać NAudio.
static class Start {
 static readonly Dictionary<string,Assembly> loaded=new Dictionary<string,Assembly>(StringComparer.OrdinalIgnoreCase);
 [STAThread] static void Main(){
  AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
  Run();
 }
 [MethodImpl(MethodImplOptions.NoInlining)] static void Run(){Easy.Main();}
 static Assembly Resolve(object sender,ResolveEventArgs args){
  string name=new AssemblyName(args.Name).Name;
  lock(loaded){
   Assembly a;
   if(loaded.TryGetValue(name,out a))return a;
   using(var s=typeof(Start).Assembly.GetManifestResourceStream(name+".dll")){
    if(s==null)return null;
    using(var m=new MemoryStream()){s.CopyTo(m);a=Assembly.Load(m.ToArray());}
   }
   loaded[name]=a;return a;
  }
 }
}
