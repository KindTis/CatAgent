# CatAgent App Server + Native Overlay Design

## 1. 목적

`catagent`를 통해 실행된 Codex 세션의 이벤트를 수집하고, Windows 네이티브 오버레이 앱에서 캐릭터 애니메이션과 상태/토큰 정보를 실시간으로 표시한다.

핵심 목표:

- `catagent`가 App Server를 자동 기동하고 이벤트를 수신한다.
- `catagent`가 Named Pipe로 네이티브 앱에 정규화된 상태/토큰 이벤트를 전달한다.
- 네이티브 앱은 borderless/always-on-top UI에서 스프라이트 애니메이션을 재생한다.

## 2. 요구사항 확정

- 네이티브 앱 기술: WPF (.NET 8)
- App Server 연결: `catagent`가 자동 기동
- `catagent` ↔ 네이티브 앱 통신: Named Pipe
- 네이티브 앱 실행: `catagent`가 자동 실행
- 상태 오버레이 기본값: 항상 표시
- disconnect 자산: `disconnect.png`
- 애니메이션 자산:
  - idle: `idle.png`
  - token-in: `in_0.png`, `in_1.png`
  - token-out: `out_0.png`, `out_1.png`
- 프레임 전환 간격 기본값: 0.3초 (설정 가능)
- 토큰 증가 시 애니메이션 burst 기본값: 1.0초 1회 (설정 가능)

## 3. 접근안 비교

### A. 단일 오케스트레이터 (선택)

`catagent`가 App Server/Codex/네이티브 앱 실행과 이벤트 브로커 역할을 모두 담당한다.

- 장점: 실행 경로 단순, 디버깅 용이, 책임 경계 명확(`catagent=오케스트레이션`, `WPF=렌더링`)
- 단점: `catagent` 모듈 책임 증가

### B. 중간 브로커 프로세스 분리

별도 브로커가 App Server 이벤트를 받아 WPF로 전달한다.

- 장점: 역할 분리
- 단점: 프로세스/배포 복잡도 증가

### C. WPF 직접 App Server 구독

WPF 앱이 App Server를 직접 구독한다.

- 장점: 구성 요소 수 감소
- 단점: 런처와 표시 앱 결합 증가, 실행/복구 제어 난이도 상승

결론: A 채택

## 4. 시스템 아키텍처

### 4.1 프로세스 구성

1. 사용자: `catagent ...` 실행
2. `catagent`:
   - App Server 자동 기동
   - 네이티브 WPF 앱 자동 기동
   - Codex 실행
   - App Server 이벤트 구독
3. `catagent`:
   - 이벤트 정규화(`disconnect|idle|active`, `tokenInTotal`, `tokenOutTotal`)
   - Named Pipe JSON Lines 송신
4. WPF 앱:
   - 이벤트 수신
   - 상태/토큰 UI 갱신
   - 애니메이션 큐 재생

### 4.2 책임 분리

- `catagent`
  - 실행 오케스트레이션
  - 이벤트 수집/정규화
  - Pipe 송신/재연결
- WPF 앱
  - 창/렌더링/UI
  - 애니메이션 큐 관리
  - hover 메뉴 동작

## 5. 데이터 계약 (Named Pipe JSONL)

한 줄에 하나의 JSON 메시지:

```json
{"v":1,"type":"state","state":"active","tokenInTotal":120,"tokenOutTotal":340,"ts":"2026-03-29T10:00:00+09:00"}
```

```json
{"v":1,"type":"heartbeat","state":"idle","tokenInTotal":130,"tokenOutTotal":360,"ts":"2026-03-29T10:00:05+09:00"}
```

필드:

- `v`: 프로토콜 버전
- `type`: `state | heartbeat`
- `state`: `disconnect | idle | active`
- `tokenInTotal`: 누적 입력 토큰
- `tokenOutTotal`: 누적 출력 토큰
- `ts`: ISO-8601 timestamp

송신 규칙:

- 이벤트 수신 시 즉시 `state` 전송
- heartbeat 주기 전송(예: 1초)
- 수신 앱 재연결 시 최신 상태 1건 재전송

## 6. WPF UI/UX 설계

### 6.1 창 특성

- Borderless: `WindowStyle=None`
- 투명/알파: `AllowsTransparency=True`, `Background=Transparent`
- Always on top: `Topmost=True`
- 프레임/타이틀바 없음

### 6.2 상태 표시

- 기본: 항상 표시
- 텍스트 예시:
  - `State: idle`
  - `IN: 123`
  - `OUT: 456`
- 메뉴로 토글 가능

### 6.3 Hover 메뉴

- 마우스 hover 시 좌측 상단 햄버거 아이콘 표시
- 메뉴 항목:
  1. `상태표시 항상표시/숨기기` 토글
  2. `종료`

## 7. 애니메이션 설계

### 7.1 자산 로딩 규약

- `catimages/idle.png`
- `catimages/disconnect.png`
- `catimages/in_0.png`
- `catimages/in_1.png`
- `catimages/out_0.png`
- `catimages/out_1.png`

### 7.2 큐잉 규칙

수신 이벤트마다 이전/현재 누적값 비교:

- `deltaIn = newIn - prevIn`
- `deltaOut = newOut - prevOut`

동작:

- `deltaIn > 0` 이면 `IN` burst 1개 큐잉
- `deltaOut > 0` 이면 `OUT` burst 1개 큐잉
- 둘 다 증가 시 `IN -> OUT` 순서 큐잉
- 큐가 비면 상태별 기본 이미지 표시:
  - `disconnect`: `disconnect.png`
  - 그 외: `idle.png`

### 7.3 프레임 재생

- `IN` burst: `in_0` ↔ `in_1` 반복
- `OUT` burst: `out_0` ↔ `out_1` 반복
- 프레임 간격 기본 `0.3초`, 설정 가능
- burst 길이 기본 `1.0초`, 설정 가능
- 현재 burst 정책: 증가량과 무관하게 1회
- 향후 확장: 증가량 비례 재생 시간 정책 추가 가능

## 8. 설정 항목

공통 설정(초기값):

- `AnimationFrameIntervalSeconds = 0.3`
- `AnimationBurstSeconds = 1.0`
- `OverlayTextVisible = true`
- `HeartbeatTimeoutSeconds = 5`

설정은 추후 파일(JSON) 또는 커맨드라인 인자로 확장한다.

## 9. 장애/복구 정책

- App Server 연결 실패:
  - `state=disconnect` 송신
  - 재시도(backoff)
- Pipe 연결 끊김:
  - `catagent`는 재수락 대기
  - WPF는 재연결 시도
- heartbeat timeout:
  - WPF는 `disconnect` 표시로 전환
- 네이티브 앱 종료:
  - `catagent`는 Codex 세션 유지(초기 정책)

## 10. 테스트 전략

### 10.1 catagent

- 이벤트 어댑터 단위 테스트:
  - App Server 이벤트 -> 내부 표준 이벤트 변환
- 파이프 송신 테스트:
  - JSONL 포맷/재연결 시 최신 상태 재전송
- 상태 집계 테스트:
  - `disconnect|idle|active` 전환 및 token 누적 반영

### 10.2 WPF

- 애니메이션 큐 로직 단위 테스트:
  - `(10,10)->(10,20)`이면 OUT burst 1개
  - `(10,10)->(20,30)`이면 IN 후 OUT
- UI 수동 테스트:
  - hover 메뉴 표시
  - 오버레이 토글
  - 종료 메뉴 동작
  - 투명 알파 렌더링 확인

## 11. 범위 외 (이번 단계 제외)

- 증가량 비례 애니메이션 시간 정책
- 복수 캐릭터/레이아웃 편집
- 고급 물리/전환 효과

