$ErrorActionPreference='Stop'
$reader=Join-Path $PSScriptRoot 'read-room.ps1'
$base='/Game/Glow/Maps/Runs/Prologue/B0_Room_003'
$names=@("$base/B0_Room_003","$base/B0_Room_003_Data")
foreach ($layer in 'Terrain','Foliage','Render','Gameplay','Vista','VFX','Cameras','Cinematics') {$names+="$base/Sublevels/B0_Room_003_$layer"}
$cin='/Game/Glow/Cinematics/Intros/Machines/BroadheadIntro'
$names+=("$cin/LS_BroadheadIntro_Actors","$cin/Shots/LS_BroadheadIntro_Shot010",'/Game/Glow/VFX/Common/Blueprints/BP_Water','/Game/Glow/VFX/Common/Blueprints/BP_Waterfall','/Game/Glow/VFX/Effects/Environmental/NS_Falling_Leaf')
$names+=@(Get-Content 'RecoveredArt/LEGO地平线大冒险/注册表.tsv' -Encoding utf8 | Where-Object {$_ -match '^GoboLegoColor\s'} | ForEach-Object {($_ -split "`t")[1]})
& $reader @names
if($LASTEXITCODE){exit $LASTEXITCODE}
& $reader -Colors
if($LASTEXITCODE){exit $LASTEXITCODE}
python -B -X utf8 "$PSScriptRoot/prepare.py"
exit $LASTEXITCODE
