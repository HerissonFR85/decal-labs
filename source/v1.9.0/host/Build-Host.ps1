param([Parameter(Mandatory=$true)][string]$WebView2SdkFiles,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot;$out=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $out){throw 'Use a new empty output directory.'}
$ico=Join-Path $root '..\installer\Brand-Herisson-Multi.ico'
if((Get-FileHash -LiteralPath $ico).Hash -ne '701E3CA1862076C40A5CCB966E30EAC1B13DB7F1066230E5144274B7351232C3'){throw 'ICO mismatch'}
New-Item -ItemType Directory -Path $out|Out-Null
foreach($name in 'Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','Microsoft-WebView2-SDK-LICENSE.txt'){
 [IO.File]::Copy((Join-Path $WebView2SdkFiles $name),(Join-Path $out $name),$false)
}
foreach($name in 'editor.html','guide.html'){[IO.File]::Copy((Join-Path $root ("..\editor\"+$name)),(Join-Path $out $name),$false)}
[IO.File]::Copy((Join-Path $root 'Decal-Labs.exe.config'),(Join-Path $out 'Decal-Labs.exe.config'),$false)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /utf8output /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll "/reference:$out\Microsoft.Web.WebView2.Core.dll" "/reference:$out\Microsoft.Web.WebView2.WinForms.dll" "/win32icon:$ico" "/resource:$ico,DecalLabs.AppIcon" "/win32manifest:$root\host.manifest" "/out:$out\Decal-Labs.exe" "$root\Host.cs" "$root\UpdateClient.cs"
if($LASTEXITCODE -ne 0){throw 'Native host compiler failed'}