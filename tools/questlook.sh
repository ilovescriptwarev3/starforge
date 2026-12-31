# questlook.sh pc|quest [Map,Map] : pictures of every map as the PC or as the headset draws it (pictures/look/), then: python tools/look.py. Unity must be closed. Everything is put back at the end.
cd /f/ODMapKit; S=/e/claude-tmp/claude/s/870836600218/scratchpad; B=backups/before_quest; A=Station/Assets; H=$A/Starforge/Shaders/GameCommon.hlsl; export LOOK=$1 LOOK_ONLY=$2 STALL=1200
tasklist | grep -qiE "^Unity\.exe" && { echo "UNITY IS OPEN"; exit 1; }; . $S/liblong.sh; unset WINDOW
if [ "$1" = quest ]; then
  [ -f $B/done ] || { echo "run quest.sh first"; exit 1; }
  back() { cp $S/common_keep.hlsl $H; cp -r $B/XR/. $A/XR/; cp $B/ProjectSettings/* Station/ProjectSettings/; cp $B/URP.asset $B/URP_Renderer.asset $A/Starforge/; cp $B/Game/*.asset $A/Starforge/Textures/Game/; cp $B/EditorUserBuildSettings.asset Station/Library/; diff -rq $B/XR $A/XR; diff -rq $B/ProjectSettings Station/ProjectSettings; for f in $B/Game/*.asset; do cmp $f $A/Starforge/Textures/Game/$(basename $f); done; cmp $B/URP.asset $A/Starforge/URP.asset; cmp $S/common_keep.hlsl $H; echo "PC settings back"; }
  cp $H $S/common_keep.hlsl; trap back EXIT; sed -i 's/^#ifdef SHADER_API_MOBILE/#if 1/' $H; grep -c "^#if 1" $H   # draw as the headset's own shaders do
  export UNITY_EXTRA="-buildTarget Android"; try 6340 5.2 StationQuestBuild.Look look_quest
else export UNITY_EXTRA="-buildTarget Win64"; try 6340 5.2 StationLook.Pictures look_pc; fi
grep -E "^KITL|^KITQ|error CS|Shader error|Crash!!!" look_$1.log | cut -c1-500 | sort -u | head -60
