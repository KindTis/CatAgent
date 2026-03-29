# CatAgent 릴리스 체크리스트

## 1) 테스트

```powershell
dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj
dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj
```

## 2) 번들 생성

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-bundle.ps1
```

검증 항목:

1. `dist/win-x64/catagent.exe`
2. `dist/win-x64/CatAgent.Overlay.exe`
3. `dist/win-x64/catimages/*`
4. `dist/win-x64/D3DCompiler_47_cor3.dll` 포함 필수 DLL

## 3) 설치 검증

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

검증 항목:

1. `%LOCALAPPDATA%\Programs\CatAgent` 설치 완료
2. `%LOCALAPPDATA%\CatAgent\bin\catagent.cmd` 생성
3. 사용자 PATH에 `%LOCALAPPDATA%\CatAgent\bin` 등록

## 4) 런타임 검증

새 터미널에서:

```powershell
codex --version
catagent -- --help
catagent
```

검증 항목:

1. `codex` 미설치/오류 시 CatAgent가 안내 후 종료
2. 정상 시 Overlay 자동 실행
3. 상태/토큰 표시 반영

## 5) 제거 검증

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\uninstall.ps1
```

검증 항목:

1. 설치 폴더 삭제
2. shim 삭제
3. PATH 항목 정리
