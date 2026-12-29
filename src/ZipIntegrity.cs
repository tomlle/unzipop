using System;
using System.Collections.Generic;
using System.IO;
internal static class ZipIntegrity {
 private static readonly uint[] table=MakeTable();
 private static uint[] MakeTable(){var t=new uint[256];for(uint i=0;i<256;i++){uint c=i;for(int j=0;j<8;j++)c=(c&1)!=0?0xedb88320U^(c>>1):c>>1;t[i]=c;}return t;}
 public static uint Update(uint crc,byte[] data,int count){for(int i=0;i<count;i++)crc=table[(crc^data[i])&255]^(crc>>8);return crc;}
 private static long Signed(ulong n){if(n>long.MaxValue)throw new InvalidDataException(ZipQuickExtract.T("ZIP64の値が正しくありません。","Invalid ZIP64 value."));return (long)n;}
 public static List<uint> ReadCentral(Stream stream){
 var r=new BinaryReader(stream); long eof=-1;int tail=(int)Math.Min(stream.Length,65557);stream.Position=stream.Length-tail;byte[] end=r.ReadBytes(tail);
 for(int i=tail-22;i>=0;i--)if(BitConverter.ToUInt32(end,i)==0x06054b50&&i+22+BitConverter.ToUInt16(end,i+20)==tail){eof=stream.Length-tail+i;break;}
 if(eof<0)throw new InvalidDataException(ZipQuickExtract.T("ZIPの末尾情報が破損しています。","Invalid ZIP end record."));
 stream.Position=eof+4;ushort disk=r.ReadUInt16(),cd=r.ReadUInt16(),local=r.ReadUInt16(),entries=r.ReadUInt16();uint size=r.ReadUInt32(),offset=r.ReadUInt32();
 if(disk!=0||cd!=0||local!=entries)throw new InvalidDataException(ZipQuickExtract.T("分割ZIPは対応していません。","Split ZIP unsupported."));
 long count=entries,cs=size,co=offset,ce=eof;
 if(eof>=20){stream.Position=eof-20;if(r.ReadUInt32()==0x07064b50){
 if(r.ReadUInt32()!=0)throw new InvalidDataException(ZipQuickExtract.T("分割ZIP64は対応していません。","Split ZIP64."));long record=Signed(r.ReadUInt64());
 if(r.ReadUInt32()!=1||record>eof-56||record<0)throw new InvalidDataException(ZipQuickExtract.T("ZIP64の位置情報が正しくありません。","Invalid ZIP64 locator."));
 stream.Position=record;if(r.ReadUInt32()!=0x06064b50)throw new InvalidDataException(ZipQuickExtract.T("ZIP64の情報が破損しています。","Invalid ZIP64 record."));long len=Signed(r.ReadUInt64());
 if(len<44||len!=eof-20-record-12)throw new InvalidDataException(ZipQuickExtract.T("ZIP64の情報サイズが正しくありません。","Invalid ZIP64 record size."));r.ReadUInt16();r.ReadUInt16();
 if(r.ReadUInt32()!=0||r.ReadUInt32()!=0)throw new InvalidDataException(ZipQuickExtract.T("分割ZIP64は対応していません。","Split ZIP64."));long n1=Signed(r.ReadUInt64());count=Signed(r.ReadUInt64());if(n1!=count)throw new InvalidDataException(ZipQuickExtract.T("分割ZIP64は対応していません。","Split ZIP64."));
 cs=Signed(r.ReadUInt64());co=Signed(r.ReadUInt64());ce=record;}}
 if(count>1000000||co<0||cs<0||co>ce||cs>ce-co||count>cs/46)throw new InvalidDataException(ZipQuickExtract.T("ZIPの管理情報が不正か、ファイル数上限（100万）を超えています。","Invalid central directory or entry count (limit 1,000,000)."));
 stream.Position=co;var crcs=new List<uint>((int)count);for(int i=0;i<count;i++){
 if(stream.Position>co+cs-46||r.ReadUInt32()!=0x02014b50)throw new InvalidDataException(ZipQuickExtract.T("ZIPのファイル情報が破損しています。","Invalid ZIP central entry."));
 r.ReadUInt16();r.ReadUInt16();ushort flag=r.ReadUInt16();if((flag&0x41)!=0)throw new InvalidDataException(ZipQuickExtract.T("パスワード付きZIPは対応していません。","Password-protected ZIP unsupported."));
 r.ReadUInt16();r.ReadUInt16();r.ReadUInt16();crcs.Add(r.ReadUInt32());r.ReadUInt32();r.ReadUInt32();ushort name=r.ReadUInt16(),extra=r.ReadUInt16(),comment=r.ReadUInt16();stream.Position+=12L+name+extra+comment;
 if(stream.Position>co+cs)throw new InvalidDataException(ZipQuickExtract.T("ZIPのファイル情報の長さが正しくありません。","Invalid ZIP central entry length."));}
 stream.Position=0;return crcs;
 }
}
