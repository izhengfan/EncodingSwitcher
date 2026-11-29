$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$root = $PSScriptRoot
$out = Join-Path $root 'bin'
$sdk = Join-Path $out 'sdk'
$sdkPackages = Join-Path $sdk 'packages'
New-Item -ItemType Directory -Force $out, $sdkPackages | Out-Null

$release = (Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full' -ErrorAction SilentlyContinue).Release
if (!$release -or $release -lt 528040) { throw '.NET Framework 4.8 runtime is required.' }

# The build toolchain comes from pinned NuGet packages, so Visual Studio is not required.
$compilerVersion = '4.14.0'
$frameworkVersion = '1.0.3'
$editorVersion = '17.14.249'
$vssdkVersion = '17.14.2142'

function Get-SdkPackage {
    param([string]$Id, [string]$Version)
    $dir = Join-Path $sdk "$Id.$Version"
    if (Test-Path (Join-Path $dir '.complete')) { return $dir }
    $nupkg = Join-Path $sdkPackages "$Id.$Version.nupkg"
    if (!(Test-Path $nupkg)) {
        if ($PSVersionTable.PSVersion.Major -lt 6) { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 }
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/$Id/$Version/$Id.$Version.nupkg" -OutFile $nupkg -UseBasicParsing
    }
    if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
    [IO.Compression.ZipFile]::ExtractToDirectory($nupkg, $dir)
    New-Item -ItemType File -Path (Join-Path $dir '.complete') | Out-Null
    return $dir
}

$compiler = Get-SdkPackage 'microsoft.net.compilers.toolset' $compilerVersion
$framework = Get-SdkPackage 'microsoft.netframework.referenceassemblies.net48' $frameworkVersion
$vssdk = Join-Path (Get-SdkPackage 'microsoft.vssdk.buildtools' $vssdkVersion) 'tools\vssdk'

$editorAssemblies = [ordered]@{
    'microsoft.visualstudio.coreutility' = 'CoreUtility'
    'microsoft.visualstudio.text.data'   = 'Text.Data'
    'microsoft.visualstudio.text.logic'  = 'Text.Logic'
    'microsoft.visualstudio.text.ui'     = 'Text.UI'
    'microsoft.visualstudio.text.ui.wpf' = 'Text.UI.Wpf'
}
foreach ($id in $editorAssemblies.Keys) { Get-SdkPackage $id $editorVersion | Out-Null }

$fx = Join-Path $framework 'build\.NETFramework\v4.8'
$refs = @('mscorlib','System','System.Core','WindowsBase','PresentationCore','PresentationFramework','System.Xaml','System.ComponentModel.Composition') | ForEach-Object { "/r:$fx\$_.dll" }
$refs += $editorAssemblies.Keys | ForEach-Object {
    $editor = Join-Path $sdk "$_.$editorVersion"
    "/r:$(Join-Path $editor "lib\net472\Microsoft.VisualStudio.$($editorAssemblies[$_]).dll")"
}

$dll = Join-Path $out 'EncodingSwitcher.dll'
& (Join-Path $compiler 'tasks\net472\csc.exe') /nologo /noconfig /nostdlib+ /target:library /optimize+ /deterministic+ "/out:$dll" $refs (Join-Path $root 'EncodingSwitcher.cs') (Join-Path $root 'Gb2312Encoding.cs') (Join-Path $root 'Messages.cs') "/resource:$root\Gb2312.map,Gb2312.map"
if ($LASTEXITCODE) { throw 'Compilation failed.' }

$files = @{ files = @(@{ path=$dll; targetPath='EncodingSwitcher.dll'; culture=''; installRoot=''; vsixSubPath=''; ngen=$null }) }
foreach ($locale in 'zh-CN','zh-TW') {
    $target = "$locale/Extension.vsixlangpack"
    $files.files += @{ path=(Join-Path $root $target); targetPath=$target; culture=''; installRoot=''; vsixSubPath=''; ngen=$null }
}
$list = Join-Path $out 'files.json'
$files | ConvertTo-Json -Depth 4 | Set-Content $list -Encoding UTF8
$package = Join-Path $out 'EncodingSwitcher.vsix'
& (Join-Path $vssdk 'bin\VsixUtil.exe') package -sourceManifest "$root/extension.vsixmanifest" -outputPath $package -files $list -is64BitBuild -setupProductArch x64 -vsixSchemaPath "$vssdk/schemas"
if ($LASTEXITCODE) { throw 'VSIX packaging failed.' }
Copy-Item $package "$root/EncodingSwitcher.vsix" -Force
Write-Host "Built $package"
