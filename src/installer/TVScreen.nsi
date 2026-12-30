; TV Screen installer. Build: makensis -DVERSION=1.5.0 TVScreen.nsi
Unicode true
!include MUI2.nsh
!include x64.nsh
!include WinVer.nsh
!include FileFunc.nsh
!ifndef APP
  !define APP "..\.."
!endif
!ifndef OUT
  !define OUT "TVScreen-Setup.exe"
!endif
!define UNINST "Software\Microsoft\Windows\CurrentVersion\Uninstall\TVScreen"
!define RUNKEY "Software\Microsoft\Windows\CurrentVersion\Run"

Name "TV Screen"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\TVScreen"      ; for this user only, so updates need no administrator
RequestExecutionLevel user
ManifestDPIAware true
SetCompressor /SOLID lzma
BrandingText "TV Screen ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey ProductName "TV Screen"
VIAddVersionKey FileDescription "TV Screen Setup"
VIAddVersionKey FileVersion "${VERSION}"
VIAddVersionKey ProductVersion "${VERSION}"
VIAddVersionKey LegalCopyright "GNU GPL version 3"

Var OnDesk
Var AutoRun
Var Rejoin
Var Box1
Var Box2
Var Box3
Var Update

!define MUI_ICON "..\TVScreen.ico"
!define MUI_UNICON "..\TVScreen.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP side.bmp
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP head.bmp
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "TV Screen ${VERSION}"
!define MUI_WELCOMEPAGE_TEXT "Use your Apple TV or MacBook as a wireless second monitor for this PC.$\r$\n$\r$\nIf TV Screen is open now, it will be closed first. Your settings and paired screens are kept.$\r$\n$\r$\nTV Screen is free software and is not made by Apple."
!insertmacro MUI_PAGE_WELCOME
Page custom Options OptionsDone
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "TV Screen is installed"
!define MUI_FINISHPAGE_TEXT "It is in your Start menu, and sits beside the clock while it runs.$\r$\n$\r$\nThe first time, press Set up in TV Screen. Windows then asks once for permission to add the second-monitor driver."
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_TEXT "Open TV Screen now"
!define MUI_FINISHPAGE_RUN_FUNCTION Open
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function Open
  SetOutPath "$INSTDIR"
  Exec '"$INSTDIR\TVScreen.exe"'
FunctionEnd

Function .onInit
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_ICONSTOP "TV Screen needs 64-bit Windows 10 or 11." /SD IDOK
    Abort
  ${EndIf}
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" Release
!ifndef TEST
  ${If} $0 < 461808
    MessageBox MB_ICONSTOP "TV Screen needs .NET Framework 4.7.2. Install it with Windows Update, then run this again." /SD IDOK
    Abort
  ${EndIf}
!endif
  StrCpy $Update 0
  ${GetParameters} $1
  ClearErrors
  ${GetOptions} $1 "/UPDATE" $2
  ${IfNot} ${Errors}
    StrCpy $Update 1
  ${EndIf}
  ; What is chosen now, or the usual choices the first time
  StrCpy $OnDesk 1
  StrCpy $AutoRun 0
  StrCpy $Rejoin 0
  ReadRegStr $0 HKCU "${UNINST}" "DisplayVersion"
  ${If} $0 != ""
  ${AndIfNot} ${FileExists} "$DESKTOP\TV Screen.lnk"
    StrCpy $OnDesk 0
  ${EndIf}
  ReadRegStr $0 HKCU "${RUNKEY}" "TV Screen"
  ${If} $0 != ""
    StrCpy $AutoRun 1
  ${EndIf}
  ClearErrors
  FileOpen $0 "$APPDATA\TVScreen\settings.txt" r
  ${IfNot} ${Errors}
    ${Do}
      ClearErrors
      FileRead $0 $1
      ${If} ${Errors}
        ${ExitDo}
      ${EndIf}
      StrCpy $2 $1 11
      ${If} $2 == "reconnect=1"
        StrCpy $Rejoin 1
      ${EndIf}
    ${Loop}
    FileClose $0
  ${EndIf}
FunctionEnd

Function Options
  !insertmacro MUI_HEADER_TEXT "Choose what you want" "You can change these later: Program settings in TV Screen."
  nsDialogs::Create 1018
  Pop $0
  ${NSD_CreateCheckBox} 0 6u 100% 12u "Put TV Screen on the &desktop"
  Pop $Box1
  ${NSD_SetState} $Box1 $OnDesk
  ${NSD_CreateLabel} 12u 19u 95% 10u "It is always in the Start menu."
  Pop $0
  ${NSD_CreateCheckBox} 0 42u 100% 12u "Start with &Windows"
  Pop $Box2
  ${NSD_SetState} $Box2 $AutoRun
  ${NSD_CreateLabel} 12u 55u 95% 10u "Opens quietly beside the clock when you sign in."
  Pop $0
  ${NSD_CreateCheckBox} 0 78u 100% 12u "&Connect by itself to the last screen"
  Pop $Box3
  ${NSD_SetState} $Box3 $Rejoin
  ${NSD_CreateLabel} 12u 91u 95% 18u "When TV Screen opens and finds the Apple TV or Mac you used last."
  Pop $0
  nsDialogs::Show
FunctionEnd

Function OptionsDone
  ${NSD_GetState} $Box1 $OnDesk
  ${NSD_GetState} $Box2 $AutoRun
  ${NSD_GetState} $Box3 $Rejoin
FunctionEnd

; Is this file free to be replaced? Waits up to 10 seconds. $R0 = 1 when it is.
!macro FREE file
  StrCpy $R0 1
  ${If} ${FileExists} "${file}"
    ${For} $R1 1 40
      StrCpy $R0 1
      ClearErrors
      FileOpen $R2 "${file}" a
      ${If} ${Errors}
        StrCpy $R0 0
        Sleep 250
      ${Else}
        FileClose $R2
        ${ExitFor}
      ${EndIf}
    ${Next}
  ${EndIf}
!macroend

Section
  SetDetailsPrint textonly
  DetailPrint "Closing TV Screen..."
  InitPluginsDir
  File "/oname=$PLUGINSDIR\TVScreen.exe" "${APP}\TVScreen.exe"
  nsExec::Exec '"$PLUGINSDIR\TVScreen.exe" --quit'
  Pop $0
  !insertmacro FREE "$INSTDIR\TVScreen.exe"
  ${If} $R0 = 1
    !insertmacro FREE "$INSTDIR\tvscreen-engine.exe"
  ${EndIf}
  ${If} $R0 = 0
    ; Nothing has been changed yet: keep the old version working.
    ${If} $Update = 1
      Call Open
    ${EndIf}
    MessageBox MB_ICONSTOP "TV Screen is still in use, so nothing was changed. Restart the PC and run this again." /SD IDOK
    Abort
  ${EndIf}

  DetailPrint "Copying..."
  SetOutPath "$INSTDIR"
  Delete "$INSTDIR\libfdk-aac-2.dll"
  File "${APP}\TVScreen.exe"
  File "${APP}\tvscreen-engine.exe"
  File "${APP}\README.txt"
  SetOutPath "$INSTDIR\licenses"
  File "${APP}\licenses\*.txt"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortCut "$SMPROGRAMS\TV Screen.lnk" "$INSTDIR\TVScreen.exe" "" "" "" "" "" "Wireless second monitor"

  WriteRegStr HKCU "${UNINST}" "DisplayName" "TV Screen"
  WriteRegStr HKCU "${UNINST}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST}" "DisplayIcon" "$INSTDIR\TVScreen.exe"
  WriteRegStr HKCU "${UNINST}" "Publisher" "TV Screen project"
  WriteRegStr HKCU "${UNINST}" "URLInfoAbout" "https://github.com/skaurazvan/TVScreen"
  WriteRegStr HKCU "${UNINST}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINST}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${UNINST}" "EstimatedSize" $0

  ${If} $Update = 1
    ; An update changes no choices.
    Exec '"$INSTDIR\TVScreen.exe" --updated'
  ${Else}
    ${If} $OnDesk = 1
      CreateShortCut "$DESKTOP\TV Screen.lnk" "$INSTDIR\TVScreen.exe"
    ${Else}
      Delete "$DESKTOP\TV Screen.lnk"
    ${EndIf}
    nsExec::Exec '"$INSTDIR\TVScreen.exe" --choose $AutoRun $Rejoin'
    Pop $0
  ${EndIf}
SectionEnd

Section Uninstall
  nsExec::Exec '"$INSTDIR\TVScreen.exe" --quit'
  Pop $0
  ${IfNot} ${Silent}
    ; The firewall permission can only be taken back by an administrator.
    ExecShellWait "runas" "$INSTDIR\TVScreen.exe" "--unsetup" SW_HIDE
  ${EndIf}
  Delete "$INSTDIR\TVScreen.exe"
  Delete "$INSTDIR\tvscreen-engine.exe"
  Delete "$INSTDIR\README.txt"
  Delete "$INSTDIR\licenses\*.txt"
  RMDir "$INSTDIR\licenses"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\TV Screen.lnk"
  Delete "$DESKTOP\TV Screen.lnk"
  DeleteRegValue HKCU "${RUNKEY}" "TV Screen"
  DeleteRegKey HKCU "${UNINST}"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "Also delete your settings and paired screens?$\r$\n$\r$\nThe Parsec Virtual Display Driver stays, because other programs may use it. You can remove it in Windows Settings > Apps." /SD IDNO IDNO keep
    Delete "$APPDATA\TVScreen\*.*"
    RMDir "$APPDATA\TVScreen"
  keep:
SectionEnd
