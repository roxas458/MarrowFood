param(
 [Parameter(Mandatory=$true)][string]$UnityExe,
 [Parameter(Mandatory=$true)][string]$UnityProject,
 [string]$GameDir,
 [string]$CompiledDll,
 [string]$InteropDir,
 [string]$LoaderDir,
 [string]$BoneLibPath,
 [switch]$PrepareOnly
)
$ErrorActionPreference='Stop'
if(!$PrepareOnly -and !$CompiledDll -and !$GameDir){throw 'Supply -CompiledDll from a successful code-only build or -GameDir for local compilation'}
if($CompiledDll -and !(Test-Path -LiteralPath $CompiledDll -PathType Leaf)){throw 'Compiled DLL missing'}
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$UnityProject=(Resolve-Path $UnityProject).Path
if(!(Test-Path $UnityExe)){throw 'Unity executable missing'}
if(!(Test-Path (Join-Path $UnityProject 'ProjectSettings/ProjectVersion.txt'))){throw 'Use an existing Extended SDK project'}
if((Get-Content (Join-Path $UnityProject 'ProjectSettings/ProjectVersion.txt') -Raw) -notmatch '2021\.3\.16f1'){throw 'Expected Patch 6 Unity 2021.3.16f1 project'}
$out=Join-Path $root 'dist'
New-Item -ItemType Directory -Force $out | Out-Null
$logs=Join-Path $out 'logs'
New-Item -ItemType Directory -Force $logs | Out-Null
$dest=Join-Path $UnityProject 'Assets/MarrowFood'
New-Item -ItemType Directory -Force $dest | Out-Null
Copy-Item (Join-Path $root 'UnityProject/Assets/MarrowFood/*') $dest -Recurse -Force
function RunUnity([string]$method,[string]$log){
  if(Test-Path -LiteralPath $log){Remove-Item -LiteralPath $log -Force}
  $argsList=@('-batchmode','-quit','-projectPath',$UnityProject,'-buildTarget','Android','-executeMethod',$method,'-logFile',$log)
  $p=Start-Process -FilePath $UnityExe -ArgumentList (($argsList|ForEach-Object{'"'+$_+'"'}) -join ' ') -Wait -PassThru
  if($p.ExitCode -ne 0){throw "Unity failed: $log"}
  if(!(Test-Path -LiteralPath $log)){throw 'Unity log missing'}
  $marker=if($method.EndsWith('.Prepare')){'MF_QUEST_PREPARE_COMPLETE'}else{'MF_QUEST_PACK_COMPLETE'}
  if(!(Select-String -LiteralPath $log -SimpleMatch $marker -Quiet)){throw "Unity method did not report completion: $log"}
  if(Select-String -LiteralPath $log -Pattern 'error CS[0-9]+:','Shader error in','Scripts have compiler errors' -Quiet){throw "Unity compiler errors: $log"}
}
RunUnity 'MarrowFood.Editor.MarrowIntegration.Prepare' (Join-Path $logs 'prepare.log')
if($PrepareOnly){Write-Host 'Prepared drafts. Assign surface cards and inspect grips in Unity before packing.';return}
$zip=Join-Path $out 'MarrowFood-0.8.3-Quest-experimental.zip'
if(Test-Path -LiteralPath $zip){Remove-Item -LiteralPath $zip -Force}
$stage=Join-Path $out 'staging'
if(Test-Path $stage){Remove-Item $stage -Recurse -Force}
$code=Join-Path $stage 'CodeMod/Mods'
$pallet=Join-Path $stage 'ContentMod/roxas458.MarrowFood'
New-Item -ItemType Directory -Force $code,$pallet | Out-Null
if($CompiledDll){
  $assembly=[System.Reflection.AssemblyName]::GetAssemblyName((Resolve-Path -LiteralPath $CompiledDll).Path)
  if($assembly.Name -ne 'MarrowFood' -or $assembly.Version.ToString() -ne '0.8.3.0'){throw 'Expected MarrowFood 0.8.3 assembly'}
  Copy-Item -LiteralPath $CompiledDll -Destination (Join-Path $code 'MarrowFood.dll')
}else{
$buildArgs=@('build',(Join-Path $root 'src/MarrowFood/MarrowFood.csproj'),'-c','Release',"-p:GameDir=$GameDir")
if($InteropDir){$buildArgs+="-p:InteropDir=$InteropDir"}
if($LoaderDir){$buildArgs+="-p:LoaderDir=$LoaderDir"}
if($BoneLibPath){$buildArgs+="-p:BoneLibPath=$BoneLibPath"}
& dotnet @buildArgs
if($LASTEXITCODE -ne 0){throw 'Game DLL compilation failed'}
Copy-Item (Join-Path $root 'src/MarrowFood/bin/Release/net6.0/MarrowFood.dll') $code
}
$env:MF_PALLET_OUTPUT=$pallet
try { RunUnity 'MarrowFood.Editor.MarrowIntegration.PackQuest' (Join-Path $logs 'pack.log') }
finally { Remove-Item Env:MF_PALLET_OUTPUT -ErrorAction SilentlyContinue }
if(!(Test-Path (Join-Path $pallet 'pallet.json'))){throw 'Missing pallet.json'}
if(!(Get-ChildItem $pallet -Recurse -File | Where-Object {$_.Extension -eq '.bundle'})){throw 'Missing Android asset bundles'}
Copy-Item (Join-Path $root 'docs/tester-guide.md') (Join-Path $stage 'INSTALL.md')
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $zip -Force
& python (Join-Path $root 'scripts/verify_quest_archive.py') $zip
if($LASTEXITCODE -ne 0){Remove-Item $zip -Force;throw 'Quest archive validation failed'}
Get-FileHash $zip -Algorithm SHA256
