using System;
using System.Runtime.InteropServices;
public static class PackageActivation {
 [ComImport,Guid("2e941141-7f97-4756-ba1d-9decde894a3d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IApplicationActivationManager {
  [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string id,[MarshalAs(UnmanagedType.LPWStr)] string args,uint options,out uint pid);
  [PreserveSig] int ActivateForFile([MarshalAs(UnmanagedType.LPWStr)] string id,IntPtr shellItems,[MarshalAs(UnmanagedType.LPWStr)] string verb,out uint pid);
  [PreserveSig] int ActivateForProtocol([MarshalAs(UnmanagedType.LPWStr)] string id,IntPtr shellItems,out uint pid);
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid iid,out IntPtr item);
 [DllImport("shell32.dll")] static extern int SHCreateShellItemArrayFromShellItem(IntPtr item,ref Guid iid,out IntPtr array);
 public static uint Activate(string id,string path){
   Guid shellItem=new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"),shellArray=new Guid("b63ea76d-1f85-456f-a19c-48159efa858b");
   IntPtr item=IntPtr.Zero,array=IntPtr.Zero;object manager=null;
   try{
    Marshal.ThrowExceptionForHR(SHCreateItemFromParsingName(path,IntPtr.Zero,ref shellItem,out item));
    Marshal.ThrowExceptionForHR(SHCreateShellItemArrayFromShellItem(item,ref shellArray,out array));
    manager=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")));uint pid;
    Marshal.ThrowExceptionForHR(((IApplicationActivationManager)manager).ActivateForFile(id,array,"open",out pid));return pid;
   }finally{if(manager!=null)Marshal.ReleaseComObject(manager);if(array!=IntPtr.Zero)Marshal.Release(array);if(item!=IntPtr.Zero)Marshal.Release(item);}
 }
}
