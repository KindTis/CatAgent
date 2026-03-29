# CatAgent 설치 가이드 (Windows)

## 빠른 설치

저장소 루트에서 아래 한 줄만 실행하면 됩니다.

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

이 스크립트가 자동으로 수행하는 작업:

1. `scripts/publish-bundle.ps1` 실행
2. `dist/win-x64` 번들 생성
3. `%LOCALAPPDATA%\Programs\CatAgent`에 설치
4. `%LOCALAPPDATA%\CatAgent\bin\catagent.cmd` 생성
5. 사용자 PATH에 `%LOCALAPPDATA%\CatAgent\bin` 등록 (중복 없이 멱등 처리)

## 설치 확인

새 터미널을 열고 아래를 실행하세요.

```powershell
catagent -- --help
```

정상이라면 Codex 도움말 또는 CatAgent 상태 로그가 출력됩니다.

## 제거

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

제거 시 설치 폴더와 shim(`catagent.cmd`)이 삭제되고, PATH 항목도 정리됩니다.

## Codex CLI 사전 조건

CatAgent는 내부적으로 `codex`를 실행합니다.

```powershell
codex --version
```

이 명령이 실패하면 CatAgent 실행 전 Codex 설치/로그인을 먼저 완료해야 합니다.
