# quest.sh [import|build] : the standalone Quest version. Unity must be closed. Everything it changes for the headset is put back at the end.
cd /f/ODMapKit; S=/e/claude-tmp/claude/s/870836600218/scratchpad; B=backups/before_quest; A=Station/Assets
tasklist | grep -qiE "^Unity\.exe" && { echo "UNITY IS OPEN"; exit 1; }
keep="$A/XR $A/Starforge/URP.asset $A/Starforge/URP_Renderer.asset $A/Starforge/Textures/Game Station/ProjectSettings"
if [ ! -f $B/done ]; then rm -rf $B; mkdir -p $B/Game; cp -r $A/XR Station/ProjectSettings $A/Starforge/URP.asset $A/Starforge/URP_Renderer.asset Station/Library/EditorUserBuildSettings.asset $B/; cp $A/Starforge/Textures/Game/*.asset $B/Game/; touch $B/done; fi
back() { cp -r $B/XR/. $A/XR/; cp $B/ProjectSettings/* Station/ProjectSettings/; cp $B/URP.asset $B/URP_Renderer.asset $A/Starforge/; cp $B/Game/*.asset $A/Starforge/Textures/Game/; cp $B/EditorUserBuildSettings.asset Station/Library/; diff -rq $B/XR $A/XR; diff -rq $B/ProjectSettings Station/ProjectSettings; for f in $B/Game/*.asset; do cmp $f $A/Starforge/Textures/Game/$(basename $f); done; cmp $B/URP.asset $A/Starforge/URP.asset; echo "PC settings back"; }
trap back EXIT
export GRADLE_USER_HOME='E:\gradle-home' UNITY_EXTRA="-buildTarget Android" STALL=1800; . $S/liblong.sh; unset WINDOW
if [ "$1" = import ]; then try 6740 5.6 StationQuestBuild.Import quest_import; grep -E "^KITQ|error CS|Crash|Out of memory" quest_import.log | head
else try 6300 5.1 StationQuestBuild.Convert quest_convert; grep -q "KITQ converted" quest_convert.log || { grep -E "^KITQ|error CS" quest_convert.log | head; exit 1; }
export DOTNET_gcServer=0 DOTNET_GCConserveMemory=7 DOTNET_PROCESSOR_COUNT=2 QUEST_CONVERTED=1 QUEST_EXPORT=1 UNITY_EXTRA="-buildTarget Android -nographics"; rm -rf Station/Library/StagingKeep; try 6300 5.1 StationQuestBuild.Build quest_build
if [ ! -f StarforgeQuest/project/launcher/build.gradle ] && [ -d Station/Temp/StagingArea ] && [ ! -d Station/Library/StagingKeep ]; then   # Unity ran out of memory in the code step
  cp -r Station/Temp/StagingArea Station/Library/StagingKeep; python tools/il2cpp_alone.py || true; echo "$(date +%H:%M) once more, with most of it done"; try 6300 5.1 StationQuestBuild.Build quest_build; fi
if [ ! -f StarforgeQuest/project/launcher/build.gradle ] && [ -d Station/Library/StagingKeep ]; then echo "$(date +%H:%M) the code step on its own"; cp quest_build.log quest_build1.log; python tools/il2cpp_alone.py && try 6300 5.1 StationQuestBuild.Build quest_build; fi
 grep -E "^KITQ|error CS|Crash!!!|Out of memory" quest_build.log | cut -c1-700 | head -40; ls -la StarforgeQuest 2>/dev/null; fi
