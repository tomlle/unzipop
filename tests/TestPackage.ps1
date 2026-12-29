$ErrorActionPreference='Stop';$p=Split-Path -Parent $PSScriptRoot
$msix="$p\release\UnziPop_1.0.0.0_x64_Store.msix"
$before=(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.zip\UserChoice' -EA SilentlyContinue).ProgId
if(Get-AppxPackage -Name 'tomlle.UnziPop'){throw 'Existing UnziPop found; refuse to modify'}
$testDir="$p\tests\UnziPop-register-"+[Guid]::NewGuid().ToString('N')
$fixture="$p\tests\UnziPop-shell-"+[Guid]::NewGuid().ToString('N');New-Item -ItemType Directory $fixture|Out-Null
Set-Content "$fixture\test.txt" "UnziPop package shell test" -Encoding utf8;Compress-Archive "$fixture\test.txt" "$fixture\UnziPop 日本語 sample.zip"
$result=[ordered]@{MSIX_SHA256=(Get-FileHash $msix).Hash;UserChoiceBefore=$before;DeveloperRegister=$false;ShellExecute=$false;ByteMatch=$false;NoExistingPackage=$true;Uninstall=$false}
try {
 try { Add-AppxPackage -Path $msix -ErrorAction Stop; $result.UnsignedPackageInstallation='unexpected success'; }catch{$result.UnsignedPackageInstallation=$_.Exception.Message}
 if(Get-AppxPackage -Name 'tomlle.UnziPop'){throw 'Package installed unexpectedly; clean up test install.'}
 $tool=Get-ChildItem "$p\tools\sdk" -Recurse -Filter makeappx.exe|Where-Object DirectoryName -Match '\\x64$'|Select-Object -First 1
 & $tool.FullName unpack /p $msix /d $testDir
 if($LASTEXITCODE -ne 0){throw 'Unpack failed'}
 $result.PayloadHashMatch=(Get-FileHash "$testDir\UnziPop.exe").Hash -eq (Get-FileHash "$p\release\UnziPop.exe").Hash
 [xml]$manifest=Get-Content "$testDir\AppxManifest.xml" -Raw
 $result.Name=[string]$manifest.Package.Identity.Name;$result.Publisher=[string]$manifest.Package.Identity.Publisher;$result.PublisherDisplayName=[string]$manifest.Package.Properties.PublisherDisplayName;$result.DisplayName=[string]$manifest.Package.Properties.DisplayName
 if($result.Name -ne 'tomlle.UnziPop' -or $result.Publisher -ne 'CN=1D289087-5C3B-4EFA-9410-93EF40941529' -or $result.PublisherDisplayName -ne 'tomlle' -or $result.DisplayName -ne 'UnziPop' -or !$result.PayloadHashMatch){throw 'Identity/hash mismatch'}
 Add-AppxPackage -Register "$testDir\AppxManifest.xml"
 $pkg=Get-AppxPackage -Name 'tomlle.UnziPop';if(!$pkg){throw 'Register failed'}
 $result.DeveloperRegister=$true;$result.PackageFamilyName=$pkg.PackageFamilyName
 $progid=(Get-Item 'Registry::HKEY_CLASSES_ROOT\.zip\OpenWithProgids').GetValueNames()|Where-Object {$_ -like 'AppX*'}|Where-Object{(Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\$_\Application" -EA SilentlyContinue).AppUserModelID -eq ($pkg.PackageFamilyName+'!UnziPop')}|Select-Object -First 1
 if(!$progid){throw 'ZIP association missing'}
 $result.ProgID=$progid
 Add-Type -TypeDefinition ([IO.File]::ReadAllText("$p\tests\ShellClassLaunch.cs"))
 [ShellClassLaunch]::Run("$fixture\UnziPop 日本語 sample.zip",$progid);$result.ShellExecute=$true
 $end=(Get-Date).AddSeconds(15);while(!(Test-Path "$fixture\UnziPop 日本語 sample\test.txt") -and (Get-Date) -lt $end){Start-Sleep -Milliseconds 150}
 $result.ByteMatch=(Test-Path "$fixture\UnziPop 日本語 sample\test.txt") -and ((Get-FileHash "$fixture\test.txt").Hash -eq (Get-FileHash "$fixture\UnziPop 日本語 sample\test.txt").Hash)
 if(!$result.ByteMatch){throw 'Shell result mismatch'}
 [ShellClassLaunch]::Run("$fixture\UnziPop 日本語 sample.zip",$progid)
 $end=(Get-Date).AddSeconds(15);while(!(Test-Path "$fixture\UnziPop 日本語 sample (2)\test.txt") -and (Get-Date) -lt $end){Start-Sleep -Milliseconds 150}
 $result.RepeatedExtraction=(Test-Path "$fixture\UnziPop 日本語 sample (2)\test.txt") -and ((Get-FileHash "$fixture\test.txt").Hash -eq (Get-FileHash "$fixture\UnziPop 日本語 sample (2)\test.txt").Hash)
 if(!$result.RepeatedExtraction){throw 'Repeated shell extraction mismatch'}
} catch { $result.TestError=$_.Exception.Message;Write-Warning $_ } finally {
 $pkg=Get-AppxPackage -Name 'tomlle.UnziPop';if($pkg){Remove-AppxPackage -Package $pkg.PackageFullName}
 $result.Uninstall=(!(Get-AppxPackage -Name 'tomlle.UnziPop'))
 $result.UserChoiceAfter=(Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.zip\UserChoice' -EA SilentlyContinue).ProgId
 $result|ConvertTo-Json|Tee-Object -FilePath "$p\tests\UnziPop-Package-QA.json"
 foreach($x in @($testDir,$fixture)){if((Split-Path -Parent ([IO.Path]::GetFullPath($x))) -eq "$p\tests" -and (Split-Path -Leaf $x) -match '^UnziPop-(register|shell)-[0-9a-f]{32}$' -and (Test-Path $x)){Remove-Item -LiteralPath $x -Recurse -Force}}
}
if(!$result.ByteMatch -or !$result.RepeatedExtraction -or !$result.Uninstall -or $result.UserChoiceBefore -ne $result.UserChoiceAfter){throw 'Shell QA did not pass'}
