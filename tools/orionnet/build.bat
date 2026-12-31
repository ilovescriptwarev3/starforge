@echo off
call "C:\Program Files\Microsoft Visual Studio\18\Community\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d F:\ODMapKit\tools\orionnet
if not exist out mkdir out
set L=E:\photon-sdk\RealtimeCore\lib\windows\x86_64
cl /nologo /std:c++20 /O2 /MT /EHsc /LD /DNOMINMAX /DWIN32_LEAN_AND_MEAN /I E:\photon-sdk orionnet.cpp /Fo:out\ /Fe:out\orionnet.dll /link /OPT:REF %L%\voice_windows_x86_64_release_mt.lib %L%\PhotonVoice-cpp_windows_x86_64_release_mt.lib %L%\opus_egpv_windows_x86_64_release_mt.lib %L%\matchmaking_windows_x86_64_release_mt.lib %L%\common_windows_x86_64_release_mt.lib %L%\LoadBalancing-cpp_windows_x86_64_release_mt.lib %L%\Photon-cpp_windows_x86_64_release_mt.lib %L%\Common-cpp_windows_x86_64_release_mt.lib winhttp.lib Bcrypt.lib ws2_32.lib winmm.lib ole32.lib user32.lib advapi32.lib crypt32.lib
