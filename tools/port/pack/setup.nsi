; The one setup file for Windows; made by tools/port/setup_file.sh, which gives VER, SRC and OUT
Unicode true
Target amd64-unicode
!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
Name "DEEPMAW version ${VER} (test)"
OutFile "${OUT}"
RequestExecutionLevel user
SetCompressor /SOLID lzma
SetCompressorDictSize 64
InstallDir "$LOCALAPPDATA\Programs\DEEPMAW"
InstallDirRegKey HKCU "Software\DEEPMAW" "InstallDir"
BrandingText "DEEPMAW"
!define MUI_WELCOMEPAGE_TEXT "This puts DEEPMAW on your PC, for your user only. It needs about 1 GB, and 1 GB more when the game prepares its pictures at the first start.$\r$\n$\r$\nClose DEEPMAW first if it is running. Your saved game is kept.$\r$\n$\r$\nClick Next to continue."
!define MUI_FINISHPAGE_RUN "$INSTDIR\DEEPMAW.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Start DEEPMAW"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\README.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "Show the keys and how to play with a friend"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP "DEEPMAW needs 64-bit Windows."
    Abort
  ${EndIf}
FunctionEnd
Section
  SetOutPath "$INSTDIR"
  ; the program parts of an older version, by name; nothing else in the folder is touched
  RMDir /r "$INSTDIR\data_DEEPMAW_windows_x86_64"
  File "${SRC}/DEEPMAW.exe"
  File "${SRC}/DEEPMAW.pck"
  File "${SRC}/LICENCES.txt"
  File "${SRC}/Speed test.cmd"
  File "${SRC}/README.txt"
  SetOutPath "$INSTDIR\data_DEEPMAW_windows_x86_64"
  File /r "${SRC}/data_DEEPMAW_windows_x86_64/*"
  SetOutPath "$INSTDIR"
  WriteUninstaller "$INSTDIR\Remove DEEPMAW.exe"
  CreateShortcut "$SMPROGRAMS\DEEPMAW.lnk" "$INSTDIR\DEEPMAW.exe"
  CreateShortcut "$DESKTOP\DEEPMAW.lnk" "$INSTDIR\DEEPMAW.exe"
  WriteRegStr HKCU "Software\DEEPMAW" "InstallDir" "$INSTDIR"
  !define U "Software\Microsoft\Windows\CurrentVersion\Uninstall\DEEPMAW"
  WriteRegStr HKCU "${U}" "DisplayName" "DEEPMAW (test version ${VER})"
  WriteRegStr HKCU "${U}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${U}" "DisplayIcon" "$INSTDIR\DEEPMAW.exe"
  WriteRegStr HKCU "${U}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${U}" "UninstallString" '"$INSTDIR\Remove DEEPMAW.exe"'
  WriteRegDWORD HKCU "${U}" "NoModify" 1
  WriteRegDWORD HKCU "${U}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKCU "${U}" "EstimatedSize" $0
SectionEnd
Section Uninstall
  RMDir /r "$INSTDIR\data_DEEPMAW_windows_x86_64"
  Delete "$INSTDIR\DEEPMAW.exe"
  Delete "$INSTDIR\DEEPMAW.pck"
  Delete "$INSTDIR\LICENCES.txt"
  Delete "$INSTDIR\README.txt"
  Delete "$INSTDIR\Speed test.cmd"
  Delete "$INSTDIR\DEEPMAW speed test result.txt"
  Delete "$INSTDIR\Remove DEEPMAW.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\DEEPMAW.lnk"
  Delete "$DESKTOP\DEEPMAW.lnk"
  DeleteRegKey HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\DEEPMAW"
  DeleteRegKey HKCU "Software\DEEPMAW"
SectionEnd
