param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference='Stop'
$root=(Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$source=Join-Path $root 'UnityProject'
$Destination=[IO.Path]::GetFullPath($Destination)
if(Test-Path $Destination){
 if(@(Get-ChildItem -LiteralPath $Destination -Force).Count -gt 0){throw 'Use a new empty Unity project directory; existing projects are not overwritten.'}
}
$revision='82c6342d66067027243286b28ad7c6a7f681579e'
$tmp=Join-Path ([IO.Path]::GetTempPath()) ('marrow-companion-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force $tmp | Out-Null
try{
 & git -C $tmp init --quiet
 if($LASTEXITCODE -ne 0){throw 'git init failed'}
 & git -C $tmp remote add origin https://github.com/notnotnotswipez/Marrow-ExtendedSDK-MAINTAINED.git
 if($LASTEXITCODE -ne 0){throw 'git remote failed'}
 & git -C $tmp fetch --depth 1 origin $revision
 if($LASTEXITCODE -ne 0){throw 'Could not fetch pinned SDK companion'}
 & git -C $tmp checkout --quiet --detach FETCH_HEAD
 if($LASTEXITCODE -ne 0){throw 'SDK checkout failed'}
 if(((& git -C $tmp rev-parse HEAD)|Out-String).Trim() -ne $revision){throw 'Wrong SDK revision'}
 New-Item -ItemType Directory -Force $Destination | Out-Null
 foreach($name in 'Assets','Packages','ProjectSettings'){
   Copy-Item (Join-Path $source $name) $Destination -Recurse
 }
 $companion=Join-Path $Destination 'Assets/ExtendedSDK'
 New-Item -ItemType Directory -Force $companion | Out-Null
 # Keep source assets and their .meta files; never copy git metadata.
 Get-ChildItem -LiteralPath $tmp -Force | Where-Object {$_.Name -ne '.git' -and $_.Name -ne '.github'} | ForEach-Object {
   Copy-Item -LiteralPath $_.FullName -Destination $companion -Recurse -Force
 }
 Write-Host "Prepared project: $Destination"
 Write-Host 'Open with licensed Unity 2021.3.16f1, Android Build Support. Resolve SDK dependencies and validate project settings before packing.'
}finally{
 Remove-Item -LiteralPath $tmp -Recurse -Force
}
