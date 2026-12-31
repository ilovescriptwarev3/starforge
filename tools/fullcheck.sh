# fullcheck.sh : rebuild the scenes, then the kiosk, picture and gameplay checks one after another
cd /f/ODMapKit; rm -f fc*.txt
CAP_GB=6.5 STALL=100 timeout 1500 python tools/unity_safe.py StationBuilder.Update fc1 quit > fc1.txt 2>&1
KITK_PLACES=Transit bash tools/kiosktest.sh > fc2.txt 2>&1
KITK_PLACES=Parkour bash tools/kiosktest.sh > fc2b.txt 2>&1
CAP_GB=5.5 STALL=100 timeout 600 python tools/unity_safe.py StationBuilder.CheckLight fc3 quit > fc3.txt 2>&1
CAP_GB=5.5 STALL=100 timeout 600 python tools/unity_safe.py StationTests.Pictures fc4 quit > fc4.txt 2>&1
CAP_GB=5.5 STALL=100 timeout 600 python tools/unity_safe.py StationTests.Shop fc5 quit > fc5.txt 2>&1
CAP_GB=6.5 STALL=100 timeout 1500 python tools/unity_safe.py StationTests.Play fc6 > fc6.txt 2>&1
cat fc*.txt | cut -c1-500
