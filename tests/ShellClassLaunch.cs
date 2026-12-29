using System;
using System.Runtime.InteropServices;
public static class ShellClassLaunch {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct SEI { public int cbSize;public uint fMask;public IntPtr hwnd;public string lpVerb;public string lpFile;public string lpParameters;public string lpDirectory;public int nShow;public IntPtr hInstApp,lpIDList;public string lpClass;public IntPtr hkeyClass;public uint dwHotKey;public IntPtr hIcon,hProcess; }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool ShellExecuteEx(ref SEI info);
 [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
 public static void Run(string file,string cls){
 var info=new SEI();info.cbSize=Marshal.SizeOf(typeof(SEI));info.fMask=0x00000001|0x00000040|0x00000400;info.lpVerb="open";info.lpFile=file;info.lpClass=cls;info.nShow=1;
 if(!ShellExecuteEx(ref info))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());if(info.hProcess!=IntPtr.Zero)CloseHandle(info.hProcess);}
}
