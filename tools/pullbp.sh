# pullbp.sh <list> : game blueprints as JSON into raw/bp, a few at a time (big batches run out of memory)
cd /f/ODMapKit; export DOTNET_ROOT='F:\a2rip\dotnet' MSYS_NO_PATHCONV=1; rm -f tools/ODBp/part_*
while read -r f; do n=$(basename "$f" .uasset); s=$(stat -c %s "raw/bp/$n.json" 2>/dev/null || echo 0); [ "$s" -gt 10 ] || { rm -f "raw/bp/$n.json"; echo "$f"; }; done < <(tr -d '\r' < "$1") | split -l ${2:-9} - tools/ODBp/part_
for p in tools/ODBp/part_*; do [ -s "$p" ] && timeout 45 python tools/run_safe.py 3.5 'F:/a2rip/dotnet/dotnet.exe' F:/ODMapKit/tools/ODBp/bin/out/ODBp.dll "F:/Early-ZDrift-District-Update/A2/Content/Paks" "F:/5.5.3-74381+++A2+pod-cosmetics-staging-A2.usmap" F:/ODMapKit/$p F:/ODMapKit/raw/bp 2>&1 | grep -v "^exit 0"; done; rm -f tools/ODBp/part_*
