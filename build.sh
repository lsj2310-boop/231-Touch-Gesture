#!/bin/sh
# 필요: mono-mcs, nsis, python3-pil
set -e
cd "$(dirname "$0")"; mkdir -p out
python3 build/icon.py
mcs -nologo -target:winexe -platform:anycpu -optimize+ -sdk:4.5 -win32icon:build/icon.ico -out:out/231TouchGesture.exe -r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll src/*.cs
(cd build && makensis -V2 installer.nsi)
