$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$version='10.0.28000.3231'
New-Item -ItemType Directory "$root\tools" -Force|Out-Null
Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.buildtools/$version/microsoft.windows.sdk.buildtools.$version.nupkg" -OutFile "$root\tools\sdk.zip"
Expand-Archive "$root\tools\sdk.zip" "$root\tools\sdk" -Force
Get-ChildItem "$root\tools\sdk" -Recurse -Filter makeappx.exe | Select-Object FullName
