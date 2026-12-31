# gametest.sh : plays the whole game from launch (Unity must be closed)
cd /f/ODMapKit; CAP_GB=${CAP_GB:-5.6} STALL=90 timeout 900 python tools/unity_safe.py StationTests.Game ft1 > ft1.txt 2>&1; cat ft1.txt; if grep -q "not starting" ft1.txt; then echo "DID NOT RUN"; exit 1; fi; grep -E "KITF|FLOW|error CS|out of memory|xception:" ft1.log | grep -v "XR\]" | cut -c1-900
