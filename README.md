# 🐱 CatAgent

Codex CLI 사용량(상태/토큰)을 오버레이 캐릭터 애니메이션으로 보여주는 Windows용 런처 프로젝트입니다.

## ✨ 주요 특징

- 🚀 `catagent` 단일 명령으로 Codex 실행
- 🖼️ `CatAgent.Overlay.exe` 자동 실행 (Always-on-top 오버레이)
- 📊 상태 표시: `미연결 / 대기 / 작업중`
- 🔢 토큰 누적 표시: `IN / OUT`
- 🎞️ 작업중 애니메이션 루프 지원 (`in`/`out` 반복)
- 📦 AppData 기반 설치 스크립트 제공 (Codex CLI처럼 사용)

## 🧩 구성 요소

- `CatAgent.Launcher`: Codex 실행/프록시/상태·토큰 전달
- `CatAgent.Overlay`: WPF 오버레이 렌더링 (스프라이트/상태 UI)
- `scripts/publish-bundle.ps1`: 배포 번들 생성
- `scripts/install.ps1`: AppData 설치 + PATH 등록
- `scripts/uninstall.ps1`: 제거 + PATH 정리

## 🛠️ 요구 사항

- Windows 10/11 (x64)
- `.NET 8 SDK` (소스에서 빌드 시)
- `codex` CLI 설치 및 로그인

사전 확인:

```powershell
codex --version
```

## ⚡ 빠른 설치

저장소 루트에서 실행:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

설치 스크립트가 자동으로 수행:

1. 번들 빌드 (`dist/win-x64`)
2. `%LOCALAPPDATA%\Programs\CatAgent` 설치
3. `%LOCALAPPDATA%\CatAgent\bin\catagent.cmd` 생성
4. 사용자 PATH 등록 (중복 없이 멱등)

## ▶️ 사용 방법

새 터미널을 열고 실행:

```powershell
catagent -- --help
catagent
```

추가 인자 전달 예시:

```powershell
catagent -- --model gpt-5.4
```

## 🖥️ 오버레이 동작

- 런처 실행 시 `CatAgent.Overlay.exe` 자동 기동
- 스프라이트:
  - `idle.png`
  - `in_0.png`, `in_1.png`
  - `out_0.png`, `out_1.png`
- 토큰 증분/상태에 따라 애니메이션 큐가 갱신됩니다.

## 📦 수동 번들 생성

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-bundle.ps1
```

산출물:

- `dist/win-x64/catagent.exe`
- `dist/win-x64/CatAgent.Overlay.exe`
- `dist/win-x64/catimages/*`
- 필수 WPF 런타임 DLL

## 🧪 테스트

```powershell
dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj
dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj
```

## 🧯 문제 해결

- `catagent` 명령을 찾지 못함
  - 새 터미널을 다시 열어 PATH 반영
  - `%LOCALAPPDATA%\CatAgent\bin\catagent.cmd` 존재 확인
- 오버레이가 보이지 않음
  - `%LOCALAPPDATA%\Programs\CatAgent`에 `CatAgent.Overlay.exe`와 `catimages`가 있는지 확인
- Codex 실행 오류
  - `codex --version` 및 `codex login` 상태 확인

## 🗑️ 제거

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

## 📚 추가 문서

- [설치 가이드](docs/launcher-install.md)
- [오버레이 가이드](docs/native-overlay-install.md)
- [릴리스 체크리스트](docs/release-checklist.md)
