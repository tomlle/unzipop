using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Reflection;
using System.ComponentModel;

[assembly: AssemblyTitle("UnziPop")]
[assembly: AssemblyDescription("UnziPop - double-click ZIP extraction")]
[assembly: AssemblyProduct("UnziPop")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

internal static class ZipQuickExtract
{
    private const uint GenericRead=0x80000000, GenericWrite=0x40000000, ShareRead=1, OpenExisting=3, CreateNew=1;
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern SafeFileHandle CreateFileW(string fileName, uint access, uint share, IntPtr sa, uint creation, uint flags, IntPtr template);

    private static bool Japanese {get{return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="ja";}}
    internal static string T(string ja,string en){return Japanese?ja:en;}
    [STAThread]
    private static int Main(string[] args){
      bool test=args.Length>=2&&args[0]=="--test";
      #if QA_SCREENSHOT
      if(args.Length==3&&args[0]=="--screenshot"){System.Threading.Thread.CurrentThread.CurrentUICulture=System.Globalization.CultureInfo.GetCultureInfo(args[1]);capturePath=args[2];Setup();return 0;}
#endif
      if(args.Length==0){Setup();return 0;}
      int failures=0;foreach(string path in args){
        if(test&&path=="--test")continue;
        try{Extract(path);}catch(Exception ex){failures++;
          if(!test){
            string detail=Japanese?ex.Message:(ex is UnauthorizedAccessException?"Access denied.":ex is InvalidDataException?"Invalid, corrupted, unsafe or unsupported ZIP.":ex is IOException?"Check disk space and permissions.":"Unable to extract this ZIP.");
            MessageBox.Show(Path.GetFileName(path)+"\n\n"+detail+"\n\n"+T("元のZIPや既存フォルダは変更していません。","Your original ZIP and existing folders are unchanged."),"UnziPop",MessageBoxButtons.OK,MessageBoxIcon.Warning);
          }
        }
      }return failures==0?0:1;
    }
    #if QA_SCREENSHOT
    private static string capturePath;
#endif
    private static System.Drawing.Image LoadBrandIcon(System.Drawing.Icon fallback){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("UnziPop.Icon48.png")){if(stream==null)return fallback.ToBitmap();using(var image=System.Drawing.Image.FromStream(stream))return new System.Drawing.Bitmap(image);}}
    private static void Setup(){
      Application.EnableVisualStyles();using(var f=new Form()){
        f.Text="UnziPop";f.Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);f.StartPosition=FormStartPosition.CenterScreen;f.ClientSize=new System.Drawing.Size(680,395);f.AutoScaleMode=AutoScaleMode.Dpi;f.BackColor=System.Drawing.Color.White;f.FormBorderStyle=FormBorderStyle.FixedDialog;f.MaximizeBox=false;f.MinimizeBox=false;
        var iconBox=new PictureBox{Left=36,Top=25,Width=52,Height=52,Image=LoadBrandIcon(f.Icon),SizeMode=PictureBoxSizeMode.Zoom,TabStop=false,AccessibleName="UnziPop"};
        var brand=new Label{Left=98,Top=28,Width=540,Height=42,Font=new System.Drawing.Font("Segoe UI Semibold",22),ForeColor=System.Drawing.Color.FromArgb(85,70,93),Text="UnziPop"};
        var headline=new Label{Left=38,Top=94,Width=604,Height=50,Font=new System.Drawing.Font("Segoe UI",23,System.Drawing.FontStyle.Bold),Text=T("ZIPを、ダブルクリックで解凍。","Double-click. Unzip. Done.")};
        var body=new Label{Left=38,Top=162,Width=604,Height=112,Font=new System.Drawing.Font("Segoe UI",12),Text=T("UnziPopをZIPの既定アプリに設定すると、ダブルクリックで同じ場所の新しいフォルダーへ解凍します。成功時に画面は表示されません。\n元ZIPと既存フォルダーはそのまま残ります。","Set UnziPop as your default ZIP app, then double-click to extract into a new sibling folder. No window opens on success. Your ZIP and existing folders stay unchanged.")};
        var settings=new Button{Left=38,Top=293,Width=292,Height=48,TabIndex=0,Font=new System.Drawing.Font("Segoe UI",11),FlatStyle=FlatStyle.Flat,BackColor=System.Drawing.Color.FromArgb(85,70,93),ForeColor=System.Drawing.Color.White,Text=T("既定のアプリを設定","Open default app settings")};
        settings.Click+=(o,e)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("ms-settings:defaultapps"){UseShellExecute=true});}catch{MessageBox.Show(T("Windowsの設定から既定のアプリを開いてください。","Open Default apps in Windows Settings."));}};
        var pick=new Button{Left=350,Top=293,Width=292,Height=48,TabIndex=1,Font=new System.Drawing.Font("Segoe UI",11),FlatStyle=FlatStyle.Flat,BackColor=System.Drawing.Color.FromArgb(255,245,223),Text=T("ZIPを選択して解凍","Choose ZIP files")};
        pick.Click+=(o,e)=>{using(var dlg=new OpenFileDialog{Filter="ZIP (*.zip)|*.zip",Multiselect=true}){if(dlg.ShowDialog(f)==DialogResult.OK){f.Hide();Main(dlg.FileNames);f.Close();}}};
        settings.AccessibleName=settings.Text;pick.AccessibleName=pick.Text;settings.AccessibleDescription=T("Windows設定を開きます。","Opens Windows default app settings.");pick.AccessibleDescription=T("解凍するZIPを選びます。","Select ZIP files to extract.");f.AcceptButton=settings;f.Controls.AddRange(new Control[]{iconBox,brand,headline,body,settings,pick});
#if QA_SCREENSHOT
        if(capturePath!=null){
          f.Show();Application.DoEvents();
          using(var bitmap=new System.Drawing.Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(bitmap,new System.Drawing.Rectangle(0,0,f.Width,f.Height));
            using(var canvas=new System.Drawing.Bitmap(1600,900)){
              using(var g=System.Drawing.Graphics.FromImage(canvas)){g.Clear(System.Drawing.Color.FromArgb(237,242,246));g.DrawImageUnscaled(bitmap,(1600-bitmap.Width)/2,(900-bitmap.Height)/2);}
              canvas.Save(capturePath,System.Drawing.Imaging.ImageFormat.Png);
            }
          }f.Close();return;
        }
#endif
        Application.Run(f);
      }
    }

    // Handles Windows' Mark of the Web without losing Internet security zone metadata.
    private static byte[] ReadZone(string path)
    {
        using(SafeFileHandle handle=CreateFileW(path+":Zone.Identifier",GenericRead,ShareRead,IntPtr.Zero,OpenExisting,0,IntPtr.Zero))
        { 
            if(handle.IsInvalid)
            {
                int error=Marshal.GetLastWin32Error();
                if(error==2 || error==3 || error==1 || error==50 || error==87 || error==123) return null;
                throw new Win32Exception(error,"ZIPのセキュリティ情報を読み取れません。");
            }
            using(var stream=new FileStream(handle,FileAccess.Read))
            {
                if(stream.Length>65536) throw new IOException("ZIPのセキュリティ情報が長すぎます。");
                using(var result=new MemoryStream()) { stream.CopyTo(result); return result.ToArray(); }
            }
        }
    }
    private static void WriteZone(string path,byte[] marker)
    {
        if(marker==null) return;
        using(SafeFileHandle handle=CreateFileW(path+":Zone.Identifier",GenericWrite,ShareRead,IntPtr.Zero,CreateNew,0,IntPtr.Zero))
        {
            if(handle.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error(),"セキュリティ情報を引き継げません。");
            using(var stream=new FileStream(handle,FileAccess.Write)) stream.Write(marker,0,marker.Length);
        }
    }
    private static bool Reserved(string part)
    {
        string n=part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
        if(n=="CON"||n=="PRN"||n=="AUX"||n=="NUL"||n=="CLOCK$"||n=="CONIN$"||n=="CONOUT$") return true;
        if(n.Length==4 && (n.StartsWith("COM",StringComparison.Ordinal)||n.StartsWith("LPT",StringComparison.Ordinal)))
        {
            char c=n[3]; return (c>='1' && c<='9')||c=='¹'||c=='²'||c=='³';
        }
        return false;
    }

    private static string ValidRelative(string raw)
    {
        string s=raw.Replace('\\','/');
        while(s.StartsWith("./",StringComparison.Ordinal)) s=s.Substring(2);
        s=s.TrimEnd('/');
        if(s.Length==0) return "";
        if(s.StartsWith("/",StringComparison.Ordinal)) throw new InvalidDataException("絶対パスが含まれています。");
        string[] parts=s.Split('/');
        foreach(string part in parts)
        {
            if(part.Length==0||part=="."||part==".."||part.EndsWith(" ",StringComparison.Ordinal)||part.EndsWith(".",StringComparison.Ordinal)
                ||part.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || part.IndexOf(':')>=0 || Reserved(part))
                throw new InvalidDataException("安全でないファイル名が含まれています。");
        }
        return String.Join(Path.DirectorySeparatorChar.ToString(),parts);
    }

    private static void EnsureDirectory(string root,string relative)
    {
        if(String.IsNullOrEmpty(relative)) return;
        string current=root;
        foreach(string segment in relative.Split(Path.DirectorySeparatorChar))
        {
            current=Path.Combine(current,segment);
            Directory.CreateDirectory(current);
            if((File.GetAttributes(current)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("解凍先にシンボリックリンクが存在します。");
        }
    }

    private static void Extract(string archivePath)
    {
        string source=Path.GetFullPath(archivePath);
        if(!Path.GetExtension(source).Equals(".zip",StringComparison.OrdinalIgnoreCase)||!File.Exists(source))
            throw new ArgumentException("ZIPファイルが見つかりません。");
        string parent=Path.GetDirectoryName(source);
        string baseName=Path.GetFileNameWithoutExtension(source).TrimEnd(' ','.');
        if(baseName.Length==0||Reserved(baseName)) baseName="展開";
        string id=".ZipQuickExtract-"+Guid.NewGuid().ToString("N");
        string stage=Path.Combine(parent,id), prefix=stage+Path.DirectorySeparatorChar;
        bool created=false;
        byte[] marker=ReadZone(source);
        try
        {
            // Open read-only, never execute archive contents.
            using(var fs=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read))
            {
                var expectedCrcs=ZipIntegrity.ReadCentral(fs);
                using(var zip=new ZipArchive(fs,ZipArchiveMode.Read,false,Encoding.GetEncoding(932)))
            {
                if(zip.Entries.Count!=expectedCrcs.Count) throw new InvalidDataException("Invalid ZIP entry count.");
                var types=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
                long total=0;
                foreach(var entry in zip.Entries)
                {
                    string path=ValidRelative(entry.FullName);
                    int attr=entry.ExternalAttributes;
                    int unix=(int)((uint)attr>>16)&0xF000;
                    if((attr&0x400)!=0 || (unix!=0 && unix!=0x8000 && unix!=0x4000))
                        throw new InvalidDataException("リンクや特殊ファイルを含むZIPは安全のため展開できません。");
                    bool directory=entry.FullName.EndsWith("/")||entry.FullName.EndsWith("\\")||unix==0x4000||(attr&0x10)!=0;
                    if(path.Length==0) { if(directory) continue; throw new InvalidDataException("空のファイル名があります。"); }
                    if(directory && entry.Length!=0) throw new InvalidDataException("フォルダ項目が不正です。");
                    if(types.ContainsKey(path) && (!directory||!types[path])) throw new InvalidDataException("同じファイル名が重複しています。");
                    types[path]=directory;
                    if(!directory) total=checked(total+entry.Length);
                    string output=Path.GetFullPath(Path.Combine(stage,path));
                    if(!output.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("安全でない展開先です。");
                }
                if(total<0) throw new InvalidDataException("展開後のサイズが不正です。");
                try
                {
                    var drive=new DriveInfo(Path.GetPathRoot(parent));
                    if(drive.IsReady && total>drive.AvailableFreeSpace)
                        throw new InvalidDataException("空き容量が不足しています。");
                }
                catch(ArgumentException) { /* UNC location may not support DriveInfo. */ }
                catch(System.Security.SecurityException) { /* extraction itself still checks filesystem permissions */ }

                Directory.CreateDirectory(stage);
                created=true;
                if((File.GetAttributes(stage)&FileAttributes.ReparsePoint)!=0) throw new IOException("安全な作業フォルダを作成できません。");
                int crcIndex=0;
                foreach(var entry in zip.Entries)
                {
                    uint expectedCrc=expectedCrcs[crcIndex++];
                    string relative=ValidRelative(entry.FullName);
                    if(relative.Length==0) continue;
                    if(types[relative]) { EnsureDirectory(stage,relative); continue; }
                    EnsureDirectory(stage,Path.GetDirectoryName(relative));
                    string output=Path.Combine(stage,relative);
                    long count=0; uint crc=0xffffffffU;
                    using(var input=entry.Open())
                    using(var dest=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    {
                        byte[] buffer=new byte[131072];
                        int read;
                        while((read=input.Read(buffer,0,buffer.Length))>0)
                        {
                            count=checked(count+read);
                            if(count>entry.Length) throw new InvalidDataException("解凍サイズがZIP情報と一致しません。");
                            crc=ZipIntegrity.Update(crc,buffer,read); dest.Write(buffer,0,read);
                        }
                        if(count!=entry.Length || (crc^0xffffffffU)!=expectedCrc) throw new InvalidDataException("解凍サイズがZIP情報と一致しません。");
                    }
                    WriteZone(output,marker);
                    try { File.SetLastWriteTime(output,entry.LastWriteTime.LocalDateTime); }
                    catch(ArgumentOutOfRangeException) { }
                }
            }
            }
            for(int i=1;i<100000;i++)
            {
                string final=Path.Combine(parent,i==1?baseName:baseName+" ("+i+")");
                if(File.Exists(final)||Directory.Exists(final)) continue;
                try { Directory.Move(stage,final); created=false; return; }
                catch(IOException) { if(File.Exists(final)||Directory.Exists(final)) continue; throw; }
            }
            throw new IOException("空いているフォルダ名を見つけられませんでした。");
        }
        finally
        {
            if(created && Directory.Exists(stage))
            {
                // The only directory we delete is this invocation's newly created random staging area.
                if(Path.GetDirectoryName(Path.GetFullPath(stage)).Equals(parent,StringComparison.OrdinalIgnoreCase)
                    && Path.GetFileName(stage)==id && (File.GetAttributes(stage)&FileAttributes.ReparsePoint)==0) Directory.Delete(stage,true);
            }
        }
    }
}

