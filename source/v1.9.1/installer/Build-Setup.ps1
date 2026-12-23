param(
 [Parameter(Mandatory=$true)][string]$HostDirectory,
 [Parameter(Mandatory=$true)][string]$UpdaterDirectory,
 [Parameter(Mandatory=$true)][string]$CatalogueDirectory,
 [Parameter(Mandatory=$true)][string]$OutputDirectory,
 [switch]$Fixture,
 [switch]$Preview,
 [switch]$CatalogueOnly,
 [string]$BaselineManifest
)
$ErrorActionPreference='Stop'
if(-not $Fixture -and -not $CatalogueOnly -and -not $BaselineManifest){throw "Final production build requires the signed approved bootstrap manifest."}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$src=$PSScriptRoot; $out=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath (Join-Path $out 'Decal-Labs-1.9.1-Setup.exe')){throw 'Use a new output path.'}
function New-Archive([string]$name,[Collections.Specialized.OrderedDictionary]$files,[bool]$compress) {
 $path=Join-Path $out $name
 $entries=[Collections.Generic.List[object]]::new()
 $z=[IO.Compression.ZipFile]::Open($path,[IO.Compression.ZipArchiveMode]::Create)
 try {
  foreach($rel in $files.Keys) {
   $full=$files[$rel]; $file=Get-Item -LiteralPath $full
   if($file.PSIsContainer -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or $file.Length -le 0){throw "Invalid source file $rel"}
   $mode=if($compress){[IO.Compression.CompressionLevel]::Optimal}else{[IO.Compression.CompressionLevel]::NoCompression}
   $ent=$z.CreateEntry($rel,$mode);$ent.LastWriteTime=[DateTimeOffset]::new(2026,12,22,12,0,0,[TimeSpan]::Zero)
   $p=$ent.Open();$f=$file.OpenRead();$sha=[Security.Cryptography.SHA256]::Create();$count=0L
   try {$b=[byte[]]::new(1048576);while(($n=$f.Read($b,0,$b.Length)) -gt 0){$p.Write($b,0,$n);[void]$sha.TransformBlock($b,0,$n,$b,0);$count+=$n};[void]$sha.TransformFinalBlock([byte[]]::new(0),0,0);if($count -ne $file.Length){throw "Changed source $rel"};$hash=([BitConverter]::ToString($sha.Hash)).Replace('-','').ToLowerInvariant()}
   finally{$p.Dispose();$f.Dispose();$sha.Dispose()}
   $entries.Add([ordered]@{path=$rel;size=$count;sha256=$hash})
  }
 } finally {$z.Dispose()}
 [ordered]@{name=$name;size=(Get-Item -LiteralPath $path).Length;sha256=(Get-FileHash -LiteralPath $path).Hash.ToLowerInvariant();entries=$entries.ToArray()}
}
$hosts=@('Decal-Labs.exe','Decal-Labs.exe.config','editor.html','guide.html','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','Microsoft-WebView2-SDK-LICENSE.txt')
$helpers=@('Decal-Labs-Launcher.exe','Decal-Labs-Updater.exe','Decal-Labs-Updater-Core.dll','Decal-Labs-Updater-Core.deps.json','Decal-Labs-Updater-Core.runtimeconfig.json')
$runtimeNames=@('UpdaterRuntime')
$ap=[ordered]@{};foreach($n in $hosts){$ap[$n]=Join-Path $HostDirectory $n}
foreach($n in $helpers){$ap[$n]=Join-Path $UpdaterDirectory $n}
if($BaselineManifest){$ap['bootstrap-manifest.json']=$BaselineManifest}
foreach($r in $runtimeNames){
 $root=Join-Path $UpdaterDirectory $r
 if(-not (Test-Path -LiteralPath $root -PathType Container)){if(-not $Fixture -and -not $CatalogueOnly){throw "Missing $r"};continue}
 if((Get-Item -LiteralPath $root).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Runtime directory is a link'}
 Get-ChildItem -LiteralPath $root -Recurse -File | Sort-Object FullName | ForEach-Object {
  $key=$r+'/'+$_.FullName.Substring($root.Length+1).Replace('\','/')
  if($key -notmatch '^[A-Za-z0-9._/-]+$' -or $key.Contains('..')){throw "Unsafe runtime path $key"}
  $ap[$key]=$_.FullName
 }
}
$assets=[ordered]@{};foreach($n in @('base.bin','append.bin','catalogue-index.json')){$assets["catalogue/$n"]=Join-Path $CatalogueDirectory $n}
if(-not $Fixture){
 foreach($v in @(@('base.bin',737140933,'67ed183bef7d2ef74ed50c54ee8e8ea079328d91c42bc04c7aa6fc0e00726138'),@('append.bin',499664884,'bef0d928ec756c87015089b56bac7c9d79336985001d0a2ee3820d02b8656397'))){
  $p=$assets['catalogue/'+$v[0]]
  if((Get-Item -LiteralPath $p).Length -ne $v[1] -or (Get-FileHash -LiteralPath $p).Hash -ne $v[2]){throw "Baseline asset mismatch: $p"}
 }
 $idx=Get-Content -Raw -LiteralPath $assets['catalogue/catalogue-index.json']|ConvertFrom-Json
 if($idx.bankSize -ne 1236805817 -or ($idx.rows|Measure-Object).Count -ne 7911){throw 'Unexpected baseline rows or size'}
}
if(-not (Test-Path -LiteralPath $out)){New-Item -ItemType Directory -Path $out | Out-Null}
$catName='Decal-Labs-1.9.1-Catalogue.zip'
$catZip=Join-Path $out $catName
$catInventory=Join-Path $out 'catalogue-inventory.json'
if(Test-Path -LiteralPath $catZip){
 if($CatalogueOnly -or -not (Test-Path -LiteralPath $catInventory)){throw 'Catalogue archive exists with no expected reusable inventory'}
 $ac=Get-Content -Raw -LiteralPath $catInventory | ConvertFrom-Json
 if($ac.name -ne $catName -or $ac.entries.Count -ne 3 -or $ac.sha256 -ne (Get-FileHash -LiteralPath $catZip).Hash -or $ac.size -ne (Get-Item -LiteralPath $catZip).Length){throw 'Prepared catalogue archive changed'}
 foreach($ent in $ac.entries){if(-not $assets.Contains($ent.path) -or $ent.sha256 -ne (Get-FileHash -LiteralPath $assets[$ent.path]).Hash){throw 'Prepared catalogue contents no longer match frozen release sources'}}
}else{
 $ac=New-Archive $catName $assets $false
 Set-Content -LiteralPath $catInventory -Value ($ac|ConvertTo-Json -Depth 7) -Encoding utf8NoBOM
}
if($CatalogueOnly){$ac|ConvertTo-Json -Depth 7;return}
$archives=@((New-Archive 'Decal-Labs-1.9.1-App.zip' $ap $true),$ac)
$json=Join-Path $out 'setup-manifest.json'
Set-Content -LiteralPath $json -Value (([ordered]@{version='1.9.1';archives=$archives}|ConvertTo-Json -Depth 7)) -Encoding utf8NoBOM
$csc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$flags=@('/nologo','/warn:0','/target:winexe','/platform:x64','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll','/r:System.IO.Compression.dll','/r:System.IO.Compression.FileSystem.dll',"/resource:$src\Brand-Herisson.png,DL_BRAND_PNG","/resource:$json,DL_INSTALL_MANIFEST","/resource:$out\Decal-Labs-1.9.1-App.zip,DL_APP_PAYLOAD","/out:$out\Decal-Labs-1.9.1-Setup.exe")
$flags+="/win32manifest:$src\Setup.RC.manifest"
if($Preview){$flags+='/define:PREVIEW'}
if($Fixture){$flags+='/define:FIXTURE'}
if(Test-Path -LiteralPath "$src\Brand-Herisson-Multi.ico"){$flags+="/win32icon:$src\Brand-Herisson-Multi.ico"}
& $csc @flags "$src\Setup.RC.engine.cs" "$src\Setup.RC.ui.cs" "$src\Setup.RC.location.cs" "$src\Setup.RC.version.cs"
if($LASTEXITCODE -ne 0){throw 'Compiler failed'}
foreach($n in @('Decal-Labs-1.9.1-Setup.exe','Decal-Labs-1.9.1-Catalogue.zip')){$q=Join-Path $out $n; '{0}  {1}' -f (Get-FileHash -LiteralPath $q).Hash.ToLowerInvariant(),$n }
