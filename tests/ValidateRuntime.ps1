$ErrorActionPreference='Stop'
$p=Split-Path -Parent $PSScriptRoot
$exe="$p\release\UnziPop.exe"
$script='$a=[Reflection.Assembly]::ReflectionOnlyLoadFrom("'+$exe+'");$a.GetReferencedAssemblies() | ForEach-Object {$_.FullName}'
$refs=& "$env:windir\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -Command $script
if($LASTEXITCODE -ne 0){throw 'Reflection-only metadata inspection failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$z=[IO.Compression.ZipFile]::OpenRead("$p\release\UnziPop_1.0.0.0_x64_Store.msix")
try{$files=@($z.Entries|ForEach-Object FullName)}finally{$z.Dispose()}
$allowed=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.IO.Compression','System.IO.Compression.FileSystem')
$names=@($refs|ForEach-Object {($_ -split ',')[0]});$unexpected=@($names|Where-Object {$_ -notin $allowed})
$binary=@($files|Where-Object {$_ -match '\.(dll|exe)$'})
if($unexpected.Count -ne 0 -or $binary.Count -ne 1 -or $binary[0] -ne 'UnziPop.exe'){throw 'Unexpected runtime dependency'}
[ordered]@{Runtime='.NET Framework 4.8; Windows APIs (kernel32.dll is system-provided)';ManagedAssemblyReferences=$refs;ManagedReferenceWhitelistPassed=$true;MSIXFiles=$files;PackagedExecutableOrDll=$binary;ThirdPartyRuntimeAssemblies=0;BuildOnlyTools='Microsoft CSC/MakeAppx SDK; Pillow for local icon resize and tests only; no tools bundled'}|ConvertTo-Json -Depth 4 | Tee-Object -FilePath "$p\release\UnziPop-Runtime-Dependencies.json"