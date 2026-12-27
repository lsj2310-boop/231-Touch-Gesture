Unicode true
!include "MUI2.nsh"
!define VER "1.0.0"
!define NAME "231 터치 제스처"
!define UN "Software\Microsoft\Windows\CurrentVersion\Uninstall\231TouchGesture"
Name "${NAME}"
OutFile "..\out\231TouchGesture_Setup_${VER}.exe"
InstallDir "$LOCALAPPDATA\Programs\231 TouchGesture"
RequestExecutionLevel user
SetCompressor /SOLID lzma
BrandingText "${NAME} v${VER} | Made by Lee Sangil"
!define MUI_ICON "icon.ico"
!define MUI_UNICON "icon.ico"
!define MUI_FINISHPAGE_RUN "$INSTDIR\231TouchGesture.exe"
!define MUI_FINISHPAGE_RUN_TEXT "${NAME} 실행"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "Korean"
VIProductVersion "${VER}.0"
VIAddVersionKey /LANG=1042 "ProductName" "${NAME}"
VIAddVersionKey /LANG=1042 "CompanyName" "Lee Sangil"
VIAddVersionKey /LANG=1042 "FileDescription" "${NAME} 설치"
VIAddVersionKey /LANG=1042 "FileVersion" "${VER}"
VIAddVersionKey /LANG=1042 "LegalCopyright" "Made by Lee Sangil"

Section
  SetOutPath "$INSTDIR"
  IfFileExists "$INSTDIR\231TouchGesture.exe" 0 +3
    ExecWait '"$INSTDIR\231TouchGesture.exe" --quit'
    Sleep 1200
  File "..\out\231TouchGesture.exe"
  CreateShortcut "$SMPROGRAMS\${NAME}.lnk" "$INSTDIR\231TouchGesture.exe"
  CreateShortcut "$DESKTOP\${NAME}.lnk" "$INSTDIR\231TouchGesture.exe"
  WriteUninstaller "$INSTDIR\uninstall.exe"
  WriteRegStr HKCU "${UN}" "DisplayName" "${NAME}"
  WriteRegStr HKCU "${UN}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${UN}" "Publisher" "Lee Sangil"
  WriteRegStr HKCU "${UN}" "DisplayIcon" "$INSTDIR\231TouchGesture.exe"
  WriteRegStr HKCU "${UN}" "UninstallString" '"$INSTDIR\uninstall.exe"'
SectionEnd

Section "Uninstall"
  ; 프로그램 종료 + Windows 기본 제스처 복원 + 자동 실행 해제
  ExecWait '"$INSTDIR\231TouchGesture.exe" --uninstall'
  Sleep 1200
  Delete "$INSTDIR\231TouchGesture.exe"
  Delete "$INSTDIR\uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\${NAME}.lnk"
  Delete "$DESKTOP\${NAME}.lnk"
  RMDir /r "$APPDATA\231 TouchGesture"
  DeleteRegKey HKCU "${UN}"
SectionEnd
