# CatAgent Native Overlay 설치/실행 가이드

## 1) 빌드 및 배포 파일 생성

```powershell
dotnet publish .\src\CatAgent.Launcher\CatAgent.Launcher.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
dotnet publish .\src\CatAgent.Overlay\CatAgent.Overlay.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
```

출력 위치:

- `src\CatAgent.Launcher\bin\Release\net8.0\win-x64\publish\`
- `src\CatAgent.Overlay\bin\Release\net8.0-windows\win-x64\publish\`

## 2) 배치 폴더 구성

하나의 폴더(예: `C:\tools\catagent\`)에 아래 파일을 함께 둡니다.

- `CatAgent.Launcher.exe`
- `CatAgent.Overlay.exe`
- `catimages\idle.png`
- `catimages\disconnect.png`
- `catimages\in_0.png`
- `catimages\in_1.png`
- `catimages\out_0.png`
- `catimages\out_1.png`

중요:

- `catimages` 폴더는 `CatAgent.Overlay.exe`와 같은 디렉터리 기준으로 조회됩니다.
- 파일 인코딩/이름은 정확히 위 이름을 사용하세요.

## 3) 실행 방법

터미널에서 `catagent`로 실행하면 런처가 다음을 자동 수행합니다.

1. Named Pipe 서버 오픈 (`catagent-overlay-v1`)
2. `CatAgent.Overlay.exe` 자동 실행 시도
3. `codex app-server` 자동 기동 후 `--remote` 연결
4. Codex 실행

예시:

```powershell
catagent
catagent -- --model gpt-5.4
```

## 4) 상태/애니메이션 동작

- 상태: `미연결` / `대기` / `작업중`
- 토큰 누적: `IN`, `OUT`
- 애니메이션:
  - idle: `idle.png`
  - disconnect: `disconnect.png`
  - token-in burst: `in_0` / `in_1` 반복
  - token-out burst: `out_0` / `out_1` 반복

기본 프레임 전환 간격은 `0.3초`, burst 길이는 `1초` 기준입니다.

## 5) 문제 해결

- 오버레이가 안 뜨는 경우:
  - `CatAgent.Overlay.exe`가 런처와 같은 폴더에 있는지 확인
- 스프라이트가 안 보이는 경우:
  - `catimages` 폴더와 파일명이 정확한지 확인
- App Server 연결 실패 시:
  - 런처는 경고를 출력하고 로컬 추정 경로로 폴백합니다.
