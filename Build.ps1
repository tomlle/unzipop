param([string]$Name='tomlle.UnziPop',[string]$Publisher='CN=1D289087-5C3B-4EFA-9410-93EF40941529',[string]$PublisherDisplayName='tomlle',[string]$Version='1.0.0.0',[switch]$Store)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
if($Store -and ($Name -ne "tomlle.UnziPop" -or $Publisher -ne "CN=1D289087-5C3B-4EFA-9410-93EF40941529" -or $PublisherDisplayName -ne "tomlle" -or $Version.Split('.')[-1] -ne "0")){throw "Store identity must match Partner Center."}
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$release=Join-Path $root 'release'
New-Item -ItemType Directory $release -Force|Out-Null
& $csc /nologo /target:winexe /platform:x64 /optimize+ /win32icon:"$root\src\UnziPop.ico" "/resource:$root\store\Icon-48.png,UnziPop.Icon48.png" /out:"$release\UnziPop.exe" /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.IO.Compression.dll "$root\src\ZipQuickExtract.cs" "$root\src\ZipIntegrity.cs"
if($LASTEXITCODE -ne 0){throw 'Compile failed'}
$tool=Get-ChildItem "$root\tools\sdk" -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue|Where-Object DirectoryName -Match '\\x64$'|Select-Object -First 1
if(!$tool){$tool=Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin' -Recurse -Filter makeappx.exe -ErrorAction SilentlyContinue|Where-Object DirectoryName -Match '\\x64$'|Sort-Object FullName -Descending|Select-Object -First 1}
if(!$tool){throw 'Install official SDK or run Get-Sdk.ps1'}
$stage=Join-Path $root ('build-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $stage|Out-Null
try{
 Copy-Item "$root\package\Assets" $stage -Recurse
 Copy-Item "$release\UnziPop.exe" $stage
 [xml]$manifest=Get-Content "$root\package\AppxManifest.xml" -Raw
 $manifest.Package.Identity.Name=$Name
 $manifest.Package.Identity.Publisher=$Publisher
 $manifest.Package.Identity.Version=$Version
 $manifest.Package.Properties.PublisherDisplayName=$PublisherDisplayName
 $manifest.Save("$stage\AppxManifest.xml")
 $filename=if($Store){("UnziPop_"+$Version+"_x64_Store.msix")}else{("UnziPop_"+$Version+"_x64_Local.msix")}
 & $tool.FullName pack /d $stage /p "$release\$filename" /o
 if($LASTEXITCODE -ne 0){throw 'MakeAppx failed'}
  Get-FileHash "$release\$filename"
 if($Store){
  $zip=Join-Path $stage "upload.zip"
  Compress-Archive -LiteralPath "$release\$filename" -DestinationPath $zip -Force
  $upload=[IO.Path]::ChangeExtension("$release\$filename",'msixupload')
  Move-Item -LiteralPath $zip -Destination $upload -Force
  Get-FileHash $upload
 }
}finally{
 if((Split-Path -Parent ([IO.Path]::GetFullPath($stage))) -eq $root -and (Split-Path -Leaf $stage) -match '^build-[0-9a-f]{32}$'){Remove-Item -LiteralPath $stage -Recurse -Force}
}
