$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot\.."
$out = (New-Item -ItemType Directory -Force dist/update-0.10.0).FullName
$env:Path="$env:windir\Microsoft.NET\Framework\v4.0.30319;$env:windir\Microsoft.NET\Framework\v2.0.50727;$env:Path"
& "$env:windir\Microsoft.NET\Framework\v3.5\csc.exe" /nologo /noconfig /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /target:winexe /platform:x86 "/out:$out\Steriodeck-0.10.0-Lite-Win7.exe" /win32icon:native\assets\Steriodeck.ico packaging\Lite.cs
if ($LASTEXITCODE) {throw 'Lite compilation failed'}
foreach ($arch in 'x64','x86','Legacy') {
    $base = if ($arch -eq 'Legacy') {'dist/build/x86/legacy'} else {"dist/build/$arch"}
    $work = (New-Item -ItemType Directory "dist/portable-$arch-$(New-Guid)").FullName
    Copy-Item "$base/Steriodeck.exe","$base/TagLibSharp.dll",packaging/GUIDE.md $work
    if ($arch -ne 'Legacy') {Copy-Item "$base/WebView2Loader.dll" $work}
    Copy-Item "dist/build/$(if ($arch -eq 'Legacy') {'x86'} else {$arch})/CodecSetup.exe" $work
    Copy-Item packaging/notices $work -Recurse
    New-Item "$work/portable.flag" -ItemType File | Out-Null
    tar.exe -a -cf "$out/Steriodeck-0.10.0-Portable-$arch.zip" -C $work .
    if ($LASTEXITCODE) {throw "Archive failed for $arch"}
}
Copy-Item dist/release/Steriodeck-0.10.0-Setup-*.exe,packaging/GUIDE.md,packaging/Verify.ps1 $out
