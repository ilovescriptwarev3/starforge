# finish_maps.sh : waits until the PC has memory to spare, then rebuilds and runs every check, one after another
cd /f/ODMapKit; export PYTHONIOENCODING=utf-8
wait_free() { python -c "
import psutil,time,sys
n=0
while True:
    n=n+1 if psutil.virtual_memory().available>>20>int(sys.argv[1]) else 0
    if n>=3: break   # three times in a row, so a short dip in use does not count
    time.sleep(20)" $1; }
wait_free 6800; python tools/targets.py | head -1 | cut -c1-80; python tools/gamemat.py 2>&1 | grep materials
wait_free 6900; CAP_GB=5.8 STALL=100 timeout 900 python tools/unity_safe.py StationBuilder.UpdateLit mb2 quit; grep -E "error CS|GAMEMAT [0-9]|KITS scenes" mb2.log | sort -u | cut -c1-160
wait_free 6800; mkdir -p pictures/both; CAP_GB=5.6 STALL=100 timeout 500 python tools/unity_safe.py StationTests.MapMaterials mm1 quit
wait_free 6800; bash tools/gametest.sh | grep -vE "FLOW|shuttle door"
wait_free 7100; CAP_GB=6.0 KITK_PLACES=Transit bash tools/kiosktest.sh | grep -E "exit|ALL|errors|travel|WATCH|NOT"
wait_free 7250; CAP_GB=6.2 STALL=100 timeout 900 python tools/unity_safe.py StationTests.Play fc7 && grep KITT fc7.log | grep -vE "hand hits|sounds:" | cut -c1-230
echo ALLDONE
