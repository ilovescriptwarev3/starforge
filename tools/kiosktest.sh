# kiosktest.sh : opens, presses and photographs the kiosks (Unity must be closed)
cd /f/ODMapKit; CAP_GB=${CAP_GB:-5.6} STALL=80 timeout 580 python tools/unity_safe.py StationTests.Kiosks kt1 > kt1.txt 2>&1; cat kt1.txt; if grep -q "not starting" kt1.txt; then echo "DID NOT RUN"; exit 1; fi; grep -E "KITK|error CS|out of memory|xception:" kt1.log | sort -u | cut -c1-900; ls pictures/kiosk
