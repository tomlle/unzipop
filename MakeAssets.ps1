param([string]$Python='python')
$ErrorActionPreference='Stop'
& $Python "$PSScriptRoot\MakeAssets.py"
if($LASTEXITCODE -ne 0){throw 'Asset conversion failed. A Python environment with Pillow is required.'}
