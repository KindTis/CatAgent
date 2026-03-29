# CatAgent Overlay 실행 가이드

## 핵심 동작

`catagent` 실행 시 런처가 같은 설치 폴더의 `CatAgent.Overlay.exe`를 자동 실행합니다.

설치 폴더(`%LOCALAPPDATA%\Programs\CatAgent`)에는 아래가 함께 있어야 합니다.

- `catagent.exe`
- `CatAgent.Overlay.exe`
- `catimages\idle.png`
- `catimages\in_0.png`
- `catimages\in_1.png`
- `catimages\out_0.png`
- `catimages\out_1.png`
- WPF 런타임 DLL (`D3DCompiler_47_cor3.dll` 등)

## 권장 설치 방법

저장소 루트에서:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

수동 파일 복사는 권장하지 않습니다. 번들 구성 누락으로 Overlay가 실행되지 않을 수 있습니다.

## 동작 확인

```powershell
catagent
```

정상 동작 시:

1. Overlay 창이 자동으로 표시됨
2. 상태(`미연결/대기/작업중`)가 업데이트됨
3. 토큰 표시와 애니메이션이 반영됨

## 문제 해결

1. Overlay가 뜨지 않으면 `scripts/publish-bundle.ps1` 결과의 `dist/win-x64`에 `CatAgent.Overlay.exe`와 DLL이 있는지 확인
2. `catimages` 누락 시 캐릭터 렌더링이 되지 않음
3. `codex --version` 실패 시 런처가 사전 점검에서 종료됨
