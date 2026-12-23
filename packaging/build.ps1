param([ValidateSet('x86','x64')][string]$Arch='x64',[switch]$AppOnly)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\..\native"
try {
 $fx="$env:windir\Microsoft.NET\Framework\v4.0.30319"
 $dest=New-Item -ItemType Directory -Force "..\dist\build\$Arch"
 $flags=@('/nologo','/target:winexe',"/platform:$Arch",'/optimize+','/codepage:65001',"/out:$dest\Steriodeck.exe",'/win32icon:assets\Steriodeck.ico','/resource:assets\Steriodeck.png,logo','/resource:assets\Steriodeck.ico,icon')
 foreach($lib in 'WPF\PresentationCore','WPF\PresentationFramework','WPF\WindowsBase','System.Web.Extensions','System.Xaml','System.Runtime','System.Threading.Tasks','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime','netstandard'){
  $flags+="/reference:$fx\$lib.dll"
 }
 $flags+="/reference:packages\Windows.winmd","/resource:assets\chassis.png,chassis"
 $flags+="/resource:assets\exit.wav,exit"
 Copy-Item "packages\microsoft.web.webview2\build\native\$Arch\WebView2Loader.dll" $dest -Force
 foreach($ref in Get-ChildItem assets -Filter 'ref*.png'){$flags+="/resource:$($ref.FullName),$($ref.BaseName)"}
 foreach($lib in Get-ChildItem packages -Filter *.dll -Recurse | Where-Object { $_.Directory.Name -in 'net472','net462','netstandard2.0' -and $_.FullName -notmatch 'taglibsharp\\lib\\netstandard' }){
  $flags+="/reference:$($lib.FullName)"
  if($lib.Name -eq 'TagLibSharp.dll'){Copy-Item -LiteralPath $lib.FullName -Destination $dest.FullName}
  else{$flags+="/resource:$($lib.FullName),$($lib.Name)"}
 }
 foreach($font in Get-ChildItem assets -Filter *.ttf){$flags+="/resource:$($font.FullName),$($font.Name)"}
 $legacy=New-Item -ItemType Directory -Force "$dest\legacy"
 $oldflags=$flags|Where-Object {$_ -notmatch 'Windows.winmd|WebView2|webview2|WindowsRuntime|^/out:'}
 & "$fx\csc.exe" @oldflags /define:LEGACY "/out:$legacy\Steriodeck.exe" *.cs
 if($LASTEXITCODE){throw "Legacy build failed"}
 & "$fx\csc.exe" @flags *.cs
 if($LASTEXITCODE){throw "Compilation failed for $Arch"}
 [Reflection.AssemblyName]::GetAssemblyName("$dest\Steriodeck.exe") | Format-List Name,Version,ProcessorArchitecture
 & "$fx\csc.exe" /nologo /target:winexe /platform:x86 /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "/out:$dest\CodecSetup.exe" ..\packaging\CodecSetup.cs
 if($LASTEXITCODE){throw "Codec helper failed"}
 Copy-Item "$dest\TagLibSharp.dll" "$legacy\TagLibSharp.dll" -Force
 if($AppOnly){return}
 & ..\dist\tools\Inno6\ISCC.exe /Qp "/DArch=$Arch" ..\packaging\Steriodeck.iss
 if($LASTEXITCODE){throw "Installer failed for $Arch"}
} finally {Pop-Location}

