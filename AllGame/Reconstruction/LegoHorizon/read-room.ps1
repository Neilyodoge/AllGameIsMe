param([switch]$Colors,[Parameter(ValueFromRemainingArguments=$true)][string[]]$Names)
$ErrorActionPreference='Stop'
$bin=[IO.Path]::GetFullPath('RecoveredArt/LEGO地平线大冒险/工具/bin')
$net='D:/other/UE/UE_5.8/Engine/Binaries/ThirdParty/DotNet/10.0/win-x64'
$tool = if($Colors){'InspectColors'}else{'RoomReader'}
$f=Join-Path $PSScriptRoot ($tool+'.cs')
if (!(Test-Path "$bin/$tool.dll") -or (Get-Item $f).LastWriteTime -gt (Get-Item "$bin/$tool.dll").LastWriteTime) {
 $rsp=Get-Content "$bin/lego.rsp" | Where-Object {$_ -like '-r:*'}
 $rsp=@('-nologo','-target:exe','-langversion:preview','-nostdlib+',('-out:"'+$bin+'/'+$tool+'.dll"'))+$rsp+('"'+$f+'"')
 $rsp|Set-Content -Encoding utf8 "$bin/room.rsp"
 & "$net/dotnet.exe" "$net/sdk/10.0.203/Roslyn/bincore/csc.dll" ("@"+$bin+"/room.rsp")
 if($LASTEXITCODE){exit $LASTEXITCODE}
 Copy-Item "$bin/Lego.runtimeconfig.json" "$bin/$tool.runtimeconfig.json" -Force
}
& "$net/dotnet.exe" "$bin/$tool.dll" @Names
exit $LASTEXITCODE