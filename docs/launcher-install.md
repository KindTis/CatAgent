# CatAgent Launcher 설치 가이드 (Windows)

## 1) 단일 실행 파일로 Publish

```powershell
dotnet publish src/CatAgent.Launcher/CatAgent.Launcher.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
```

생성 결과:
- `src/CatAgent.Launcher/bin/Release/net8.0/win-x64/publish/catagent.exe`

## 2) catagent.exe 배치

권장 위치 예시:
- `C:\Tools\CatAgent\catagent.exe`

PowerShell 예시:

```powershell
New-Item -ItemType Directory -Force -Path C:\Tools\CatAgent | Out-Null
Copy-Item -LiteralPath .\src\CatAgent.Launcher\bin\Release\net8.0\win-x64\publish\catagent.exe -Destination C:\Tools\CatAgent\catagent.exe -Force
```

## 3) PATH 등록 및 동작 확인

PATH 추가(현재 사용자):

```powershell
$target = "C:\Tools\CatAgent"
[Environment]::SetEnvironmentVariable("Path", $env:Path + ";$target", "User")
```

새 터미널을 연 뒤 확인:

```powershell
catagent -- --help
```

출력이 정상적으로 표시되면 설치 완료입니다.
