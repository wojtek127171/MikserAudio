using System;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

[ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
class PolicyClient {}
[ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Policy {
 void Mix();void Format();void Reset();void Change();void Period();void SetPeriod();
 void Share();void SetShare();void Property();void SetProperty();
 [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
}
class Route {
 public static void Set(string id,int role){
  var policy=(Policy)new PolicyClient();
  try{Marshal.ThrowExceptionForHR(policy.SetDefaultEndpoint(id,role));}
  finally{Marshal.ReleaseComObject(policy);}
 }
}
