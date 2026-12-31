@echo off
title Station dashboard
cd /d "%~dp0"
python server.py
if errorlevel 1 pause
