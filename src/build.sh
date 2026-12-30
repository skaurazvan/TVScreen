#!/bin/sh
# Builds TVScreen.exe. Usage: build.sh <folder with the .NET 4.7.2 reference assemblies> <output.exe>
# Always use the real reference assemblies (NuGet: Microsoft.NETFramework.ReferenceAssemblies.net472), never Mono's own.
set -e; cd "$(dirname "$0")"; R="$1"
RES="-res:TVScreen.ico,tray.ico"; REF=""
for p in off extend copy mac_off mac_extend mac_copy; do RES="$RES -res:art/hero_$p.png,hero_$p.png"; done
for d in mscorlib System System.Core System.Windows.Forms System.Drawing System.Web.Extensions; do REF="$REF -r:$R/$d.dll"; done
mcs -nostdlib -noconfig -langversion:5 -platform:x64 -target:winexe -optimize+ -win32icon:TVScreen.ico $RES $REF -out:"$2" App.cs Ui.cs Native.cs Update.cs
