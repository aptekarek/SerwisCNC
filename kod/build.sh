#!/bin/sh
cd "$(dirname "$0")"
R=/usr/lib/mono/4.5-api
mcs -nostdlib -noconfig -r:$R/mscorlib.dll -r:$R/System.dll -r:$R/System.Core.dll -r:$R/System.Drawing.dll -r:$R/System.Windows.Forms.dll \
  -codepage:utf8 -target:winexe -win32icon:icon.ico -resource:app.html,app.html -out:SerwisCNC.exe app.cs pdf.cs &&
rm -f SerwisCNC.zip && zip -q SerwisCNC.zip SerwisCNC.exe && zip -q -FS SerwisCNC-kod.zip app.cs pdf.cs app.html icon.ico build.sh
