$ErrorActionPreference='Stop'
$stage=Join-Path $env:TEMP ('LumiPublic-'+[guid]::NewGuid().ToString('N'))
$payload=Join-Path $stage 'App'
$compiler="$PSScriptRoot\InnoSetup\ISCC.exe"
if((Get-AuthenticodeSignature $compiler).Status -ne 'Valid'){throw 'compiler'}
$root=Split-Path $PSScriptRoot -Parent
Write-Output $stage
dotnet publish "$root\Lumi.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:NuGetAudit=false "-p:PathMap=$root=/_/src" -o $payload
if($LASTEXITCODE){throw 'build'}
$allowed='Lumi.exe','使用说明.txt','Nocturne-VI.mp4','Nocturne-VI.png','Prism.cel','Prism.jpg','Lucide-LICENSE.txt','SimpleIcons-LICENSE.md'
if(Compare-Object $allowed (Get-ChildItem $payload -Force -Name)){throw 'unexpected payload'}
$doc="$payload\使用说明.txt"
$t=[IO.File]::ReadAllText($doc).Replace('完整解压后运行 Lumi.exe。','在开始菜单打开小龙娘管家。').Replace('请解压到新的可写文件夹，不要混入旧版 engine。','请安装到独立目录。')
[IO.File]::WriteAllText($doc,$t)
if((Get-FileHash "$PSScriptRoot\engine\yr.exe").Hash -ne '0BCBC58048BEF61B7A6A37602D68FDF2D23780BC1CF35ABC25AAA3E4678979EC' -or (Get-FileHash "$PSScriptRoot\engine\rl.yar").Hash -ne 'A0191C98029740DE7CC95645B861C980859BA08D1205A86B77067220A7DF4087'){throw 'engine integrity'}
& $compiler /Q "/DAppVer=1.00.1" "/DPayload=$payload" "/O$stage" "$PSScriptRoot\分发.iss"
if($LASTEXITCODE){throw 'setup'}
