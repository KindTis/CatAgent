# CatAgent Launcher 설치 가이드 (Windows)

## 1) 단일 실행 파일 Publish

```powershell
dotnet publish src/CatAgent.Launcher/CatAgent.Launcher.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
```

Publish 산출물(실제 파일명):
- `src/CatAgent.Launcher/bin/Release/net8.0/win-x64/publish/CatAgent.Launcher.exe`

## 2) `catagent.exe`로 배치

사용자 명령을 `catagent`로 고정하려면, publish 결과물 `CatAgent.Launcher.exe`를 `catagent.exe`로 복사(이름 변경)해서 배치합니다.

권장 위치:
- `C:\Tools\CatAgent\catagent.exe`

```powershell
New-Item -ItemType Directory -Force -Path C:\Tools\CatAgent | Out-Null
Copy-Item `
  -LiteralPath .\src\CatAgent.Launcher\bin\Release\net8.0\win-x64\publish\CatAgent.Launcher.exe `
  -Destination C:\Tools\CatAgent\catagent.exe `
  -Force
```

## 3) PATH 등록 (멱등 예시)

아래 예시는 같은 명령을 여러 번 실행해도 `C:\Tools\CatAgent`가 PATH에 중복 추가되지 않습니다.

```powershell
$target = "C:\Tools\CatAgent"
$userPath = [Environment]::GetEnvironmentVariable("Path", "User")
$segments = @($userPath -split ";" | Where-Object { $_ -ne "" })

if ($segments -notcontains $target) {
  $newPath = if ([string]::IsNullOrEmpty($userPath)) { $target } else { "$userPath;$target" }
  [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
}
```

새 터미널을 연 뒤 동작 확인:

```powershell
catagent -- --help
```

정상 출력이 보이면 설치 완료입니다.
