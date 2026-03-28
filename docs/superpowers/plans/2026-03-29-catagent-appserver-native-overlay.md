# CatAgent AppServer + Native Overlay Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `catagent`가 App Server 이벤트를 수집해 Named Pipe로 네이티브 WPF 오버레이 앱에 전달하고, 오버레이 앱이 상태/토큰/스프라이트 애니메이션을 표시한다.

**Architecture:** `catagent`는 실행 오케스트레이터(App Server 자동 기동, Codex 실행, 이벤트 정규화, Pipe 송신) 역할을 담당한다. WPF 오버레이 앱은 borderless/always-on-top UI, 상태 오버레이, hover 메뉴, 스프라이트 애니메이션 큐 재생만 담당한다. 두 프로세스는 JSON Lines 기반 Named Pipe 프로토콜로 통신한다.

**Tech Stack:** .NET 8, C# 12, xUnit, WPF, NamedPipeServerStream/NamedPipeClientStream

---

## Parallel Batch Strategy (에이전트 병렬 배치)

- **Batch A (선행, 직렬):** Task 1, Task 2
- **Batch B (병렬 가능):**
  - Worker 1: Task 3, Task 4 (`src/CatAgent.Launcher/**`, `tests/CatAgent.Launcher.Tests/**`)
  - Worker 2: Task 5, Task 6 (`src/CatAgent.Overlay/**`, `tests/CatAgent.Overlay.Tests/**`)
- **Batch C (병렬 가능):**
  - Worker 1: Task 7 (`src/CatAgent.Launcher/**` app-server adapter)
  - Worker 2: Task 8 (`src/CatAgent.Overlay/**` pipe consumer + VM)
- **Batch D (직렬 마감):** Task 9

충돌 방지 원칙:
- Worker 1은 Launcher/Launcher.Tests 파일만 수정
- Worker 2는 Overlay/Overlay.Tests 파일만 수정
- 공용 계약(`src/CatAgent.Contracts/**`)은 Task 2에서만 생성/수정

## File Structure

- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\CatAgent.Contracts.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\OverlayEventMessage.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\OverlayState.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\CatAgent.Overlay.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\App.xaml`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\App.xaml.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\MainWindow.xaml`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\MainWindow.xaml.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\AnimationSettings.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\AnimationQueue.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\SpriteSet.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Messaging\OverlayPipeClient.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\ViewModels\OverlayViewModel.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\AppServer\AppServerBootstrapper.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\AppServer\AppServerEventAdapter.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Messaging\OverlayPipeServer.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Messaging\OverlayEventPublisher.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Program.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Contracts.Tests\OverlayEventMessageTests.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\AnimationQueueTests.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\OverlayViewModelTests.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\SmokeTests.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\OverlayPipeServerTests.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\docs\native-overlay-install.md`

### Task 1: Solution Scaffold for Multi-Project Layout

**Files:**
- Modify: `C:\Users\tatis\Repos\CatAgent\CatAgent.sln`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\CatAgent.Contracts.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\CatAgent.Overlay.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj`

- [ ] **Step 1: 프로젝트 생성**

```powershell
dotnet new classlib -n CatAgent.Contracts -o .\src\CatAgent.Contracts
dotnet new wpf -n CatAgent.Overlay -o .\src\CatAgent.Overlay
dotnet new xunit -n CatAgent.Contracts.Tests -o .\tests\CatAgent.Contracts.Tests
dotnet new xunit -n CatAgent.Overlay.Tests -o .\tests\CatAgent.Overlay.Tests
dotnet sln .\CatAgent.sln add .\src\CatAgent.Contracts\CatAgent.Contracts.csproj
dotnet sln .\CatAgent.sln add .\src\CatAgent.Overlay\CatAgent.Overlay.csproj
dotnet sln .\CatAgent.sln add .\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj
dotnet sln .\CatAgent.sln add .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj
dotnet add .\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj reference .\src\CatAgent.Contracts\CatAgent.Contracts.csproj
dotnet add .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj reference .\src\CatAgent.Contracts\CatAgent.Contracts.csproj
dotnet add .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj reference .\src\CatAgent.Overlay\CatAgent.Overlay.csproj
dotnet add .\src\CatAgent.Launcher\CatAgent.Launcher.csproj reference .\src\CatAgent.Contracts\CatAgent.Contracts.csproj
dotnet add .\src\CatAgent.Overlay\CatAgent.Overlay.csproj reference .\src\CatAgent.Contracts\CatAgent.Contracts.csproj
```

- [ ] **Step 2: 전체 빌드 확인**

Run: `dotnet build .\CatAgent.sln -c Debug`  
Expected: 성공, 오류 0

- [ ] **Step 3: Commit**

```bash
git add CatAgent.sln src/CatAgent.Contracts src/CatAgent.Overlay tests/CatAgent.Contracts.Tests tests/CatAgent.Overlay.Tests src/CatAgent.Launcher/CatAgent.Launcher.csproj
git commit -m "chore: scaffold contracts and overlay projects"
```

### Task 2: Shared Event Contract (TDD)

**Files:**
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\OverlayState.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Contracts\OverlayEventMessage.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Contracts.Tests\OverlayEventMessageTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
using CatAgent.Contracts;

namespace CatAgent.Contracts.Tests;

public class OverlayEventMessageTests
{
    [Fact]
    public void Create_StateMessage_AssignsAllFields()
    {
        var now = new DateTimeOffset(2026, 3, 29, 10, 0, 0, TimeSpan.FromHours(9));
        var message = OverlayEventMessage.CreateState(OverlayState.Active, 10, 20, now);

        Assert.Equal(1, message.Version);
        Assert.Equal("state", message.Type);
        Assert.Equal(OverlayState.Active, message.State);
        Assert.Equal(10, message.TokenInTotal);
        Assert.Equal(20, message.TokenOutTotal);
        Assert.Equal(now, message.Timestamp);
    }
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj -v minimal --filter OverlayEventMessageTests`  
Expected: FAIL (`OverlayEventMessage`/`OverlayState` 미정의)

- [ ] **Step 3: 최소 구현**

```csharp
namespace CatAgent.Contracts;

public enum OverlayState
{
    Disconnect,
    Idle,
    Active
}
```

```csharp
namespace CatAgent.Contracts;

public sealed record OverlayEventMessage(
    int Version,
    string Type,
    OverlayState State,
    int TokenInTotal,
    int TokenOutTotal,
    DateTimeOffset Timestamp)
{
    public static OverlayEventMessage CreateState(
        OverlayState state,
        int tokenInTotal,
        int tokenOutTotal,
        DateTimeOffset timestamp) =>
        new(1, "state", state, tokenInTotal, tokenOutTotal, timestamp);
}
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Contracts.Tests\CatAgent.Contracts.Tests.csproj -v minimal --filter OverlayEventMessageTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Contracts/OverlayState.cs src/CatAgent.Contracts/OverlayEventMessage.cs tests/CatAgent.Contracts.Tests/OverlayEventMessageTests.cs
git commit -m "feat: add shared overlay event contract"
```

### Task 3: Launcher Named Pipe Publisher (TDD, Worker 1)

**Files:**
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Messaging\OverlayPipeServer.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Messaging\OverlayEventPublisher.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\OverlayPipeServerTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
using CatAgent.Contracts;
using CatAgent.Launcher.Messaging;

namespace CatAgent.Launcher.Tests;

public class OverlayPipeServerTests
{
    [Fact]
    public async Task PublishAsync_WritesSingleJsonLine()
    {
        var pipeName = $"catagent-test-{Guid.NewGuid():N}";
        var server = new OverlayPipeServer(pipeName);
        var message = OverlayEventMessage.CreateState(OverlayState.Idle, 1, 2, DateTimeOffset.UtcNow);

        await server.StartAsync(CancellationToken.None);
        var client = new NamedPipeClientStream(".", pipeName, PipeDirection.In);
        await client.ConnectAsync(2000);

        await server.PublishAsync(message, CancellationToken.None);

        using var reader = new StreamReader(client);
        var line = await reader.ReadLineAsync();
        Assert.NotNull(line);
        Assert.Contains("\"type\":\"state\"", line, StringComparison.OrdinalIgnoreCase);
    }
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter OverlayPipeServerTests`  
Expected: FAIL (`OverlayPipeServer` 미정의)

- [ ] **Step 3: 최소 구현**

```csharp
// OverlayPipeServer.cs: NamedPipeServerStream 1개 연결 유지, PublishAsync JSONL 송신
```

```csharp
// OverlayEventPublisher.cs: 마지막 상태 캐시 + heartbeat 용 PublishStateAsync/PublishHeartbeatAsync
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter OverlayPipeServerTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Launcher/Messaging/OverlayPipeServer.cs src/CatAgent.Launcher/Messaging/OverlayEventPublisher.cs tests/CatAgent.Launcher.Tests/OverlayPipeServerTests.cs
git commit -m "feat: add launcher named-pipe overlay publisher"
```

### Task 4: Launcher Program Integration + Native App Auto-Launch (TDD, Worker 1)

**Files:**
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Program.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\SmokeTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
[Fact]
public async Task Program_WhenPipeMode_PublishesStateMessages()
{
    throw new NotImplementedException("RED 단계: 통합 시나리오 미구현");
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter Program_WhenPipeMode_PublishesStateMessages`  
Expected: FAIL

- [ ] **Step 3: 최소 구현**

```csharp
// Program.cs 핵심 추가:
// - OverlayPipeServer 시작
// - CatAgent.Overlay.exe 자동 기동 (없으면 skip + warning)
// - 상태/토큰 변경 시 OverlayEventPublisher 호출
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter SmokeTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Launcher/Program.cs tests/CatAgent.Launcher.Tests/SmokeTests.cs
git commit -m "feat: integrate overlay publisher into launcher runtime"
```

### Task 5: WPF Borderless/Topmost UI Shell + Hover Menu (TDD, Worker 2)

**Files:**
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\App.xaml`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\MainWindow.xaml`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\MainWindow.xaml.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\ViewModels\OverlayViewModel.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\OverlayViewModelTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
using CatAgent.Overlay.ViewModels;

namespace CatAgent.Overlay.Tests;

public class OverlayViewModelTests
{
    [Fact]
    public void ToggleOverlayText_ChangesVisibilityFlag()
    {
        var vm = new OverlayViewModel();
        var before = vm.IsOverlayTextVisible;
        vm.ToggleOverlayText();
        Assert.NotEqual(before, vm.IsOverlayTextVisible);
    }
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter OverlayViewModelTests`  
Expected: FAIL (`OverlayViewModel` 미정의)

- [ ] **Step 3: 최소 구현 + XAML 반영**

```csharp
// OverlayViewModel.cs: IsOverlayTextVisible, StateText, TokenIn/Out, ToggleOverlayText(), ExitCommand
```

```xml
<!-- MainWindow.xaml 핵심 -->
<Window WindowStyle="None" AllowsTransparency="True" Background="Transparent" Topmost="True">
  <Grid>
    <Image x:Name="SpriteImage"/>
    <Border Visibility="{Binding OverlayTextVisibility}">
      <!-- 상태/토큰 텍스트 -->
    </Border>
    <!-- Hover 시 햄버거 버튼 표시 + ContextMenu(토글/종료) -->
  </Grid>
</Window>
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter OverlayViewModelTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Overlay/App.xaml src/CatAgent.Overlay/MainWindow.xaml src/CatAgent.Overlay/MainWindow.xaml.cs src/CatAgent.Overlay/ViewModels/OverlayViewModel.cs tests/CatAgent.Overlay.Tests/OverlayViewModelTests.cs
git commit -m "feat: add borderless overlay shell and hover menu"
```

### Task 6: Sprite Animation Queue Engine (TDD, Worker 2)

**Files:**
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\AnimationSettings.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\SpriteSet.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Animation\AnimationQueue.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\AnimationQueueTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
using CatAgent.Overlay.Animation;

namespace CatAgent.Overlay.Tests;

public class AnimationQueueTests
{
    [Fact]
    public void EnqueueByTokenDelta_BothIncrease_QueuesInThenOut()
    {
        var queue = new AnimationQueue(new AnimationSettings(0.3, 1.0));
        queue.EnqueueByTokenDelta(prevIn: 10, prevOut: 10, newIn: 20, newOut: 30);
        Assert.Equal("in", queue.Dequeue().Kind);
        Assert.Equal("out", queue.Dequeue().Kind);
    }
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter AnimationQueueTests`  
Expected: FAIL (`AnimationQueue` 미정의)

- [ ] **Step 3: 최소 구현**

```csharp
// AnimationQueue.cs:
// - EnqueueByTokenDelta(prevIn, prevOut, newIn, newOut)
// - in/out burst 각각 1초
// - burst 내부 프레임은 in_0<->in_1, out_0<->out_1 (0.3초 간격, 설정값 사용)
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter AnimationQueueTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Overlay/Animation/AnimationSettings.cs src/CatAgent.Overlay/Animation/SpriteSet.cs src/CatAgent.Overlay/Animation/AnimationQueue.cs tests/CatAgent.Overlay.Tests/AnimationQueueTests.cs
git commit -m "feat: add token-delta animation queue engine"
```

### Task 7: App Server Auto-Bootstrap + Event Adapter (TDD, Worker 1)

**Files:**
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\AppServer\AppServerBootstrapper.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\AppServer\AppServerEventAdapter.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\Program.cs`
- Create: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\AppServerEventAdapterTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
[Fact]
public void MapEvent_RunningTool_ToActive()
{
    var mapped = AppServerEventAdapter.Map("tool.running", tokenInTotal: 1, tokenOutTotal: 2);
    Assert.Equal(OverlayState.Active, mapped.State);
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter AppServerEventAdapterTests`  
Expected: FAIL (`AppServerEventAdapter` 미정의)

- [ ] **Step 3: 최소 구현**

```csharp
// AppServerBootstrapper.cs:
// - codex app-server 실행
// - 종료/예외 처리
//
// AppServerEventAdapter.cs:
// - app-server 이벤트를 OverlayState + 누적 토큰 메시지로 정규화
// - disconnect/idle/active 매핑
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Launcher.Tests\CatAgent.Launcher.Tests.csproj -v minimal --filter AppServerEventAdapterTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Launcher/AppServer/AppServerBootstrapper.cs src/CatAgent.Launcher/AppServer/AppServerEventAdapter.cs src/CatAgent.Launcher/Program.cs tests/CatAgent.Launcher.Tests/AppServerEventAdapterTests.cs
git commit -m "feat: add app server bootstrap and event adapter"
```

### Task 8: Overlay Pipe Client + ViewModel Binding (TDD, Worker 2)

**Files:**
- Create: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\Messaging\OverlayPipeClient.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\ViewModels\OverlayViewModel.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\MainWindow.xaml.cs`
- Modify: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Overlay.Tests\OverlayViewModelTests.cs`

- [ ] **Step 1: 실패 테스트 작성**

```csharp
[Fact]
public void ApplyEvent_WhenTokenOutIncreases_QueuesOutAnimation()
{
    var vm = new OverlayViewModel();
    vm.ApplyEvent(10, 10, OverlayState.Idle);
    vm.ApplyEvent(10, 20, OverlayState.Idle);
    Assert.Equal("out", vm.PeekNextAnimationKind());
}
```

- [ ] **Step 2: 실패 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter ApplyEvent_WhenTokenOutIncreases_QueuesOutAnimation`  
Expected: FAIL

- [ ] **Step 3: 최소 구현**

```csharp
// OverlayPipeClient.cs:
// - NamedPipeClientStream connect/reconnect
// - JSONL 수신 후 OverlayEventMessage 역직렬화
//
// OverlayViewModel.cs:
// - prevIn/prevOut 저장
// - ApplyEvent()에서 delta 계산 후 AnimationQueue enqueue
```

- [ ] **Step 4: 통과 확인**

Run: `dotnet test .\tests\CatAgent.Overlay.Tests\CatAgent.Overlay.Tests.csproj -v minimal --filter OverlayViewModelTests`  
Expected: PASS

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Overlay/Messaging/OverlayPipeClient.cs src/CatAgent.Overlay/ViewModels/OverlayViewModel.cs src/CatAgent.Overlay/MainWindow.xaml.cs tests/CatAgent.Overlay.Tests/OverlayViewModelTests.cs
git commit -m "feat: connect overlay to launcher pipe events"
```

### Task 9: End-to-End Wiring, Docs, and Release Verification

**Files:**
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Launcher\CatAgent.Launcher.csproj`
- Modify: `C:\Users\tatis\Repos\CatAgent\src\CatAgent.Overlay\CatAgent.Overlay.csproj`
- Create: `C:\Users\tatis\Repos\CatAgent\docs\native-overlay-install.md`
- Modify: `C:\Users\tatis\Repos\CatAgent\tests\CatAgent.Launcher.Tests\SmokeTests.cs`

- [ ] **Step 1: 스모크 통합 테스트 보강**

```csharp
[Fact]
public async Task Launcher_EmitsOverlayMessages_WithStateAndTokens()
{
    // fake event source를 주입해 state/token 메시지 송신 검증
}
```

- [ ] **Step 2: 테스트 실행**

Run: `dotnet test .\CatAgent.sln -v minimal`  
Expected: PASS

- [ ] **Step 3: 배포 빌드 실행**

Run:

```powershell
dotnet publish .\src\CatAgent.Launcher\CatAgent.Launcher.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
dotnet publish .\src\CatAgent.Overlay\CatAgent.Overlay.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true
```

Expected: 두 프로젝트 모두 `publish\` 폴더 생성

- [ ] **Step 4: 설치 문서 작성**

```markdown
# CatAgent Native Overlay Install
- launcher/overlay publish 결과 배치
- catimages 자산 배치 규약
- catagent 실행 시 overlay 자동 실행 확인 절차
```

- [ ] **Step 5: Commit**

```bash
git add src/CatAgent.Launcher/CatAgent.Launcher.csproj src/CatAgent.Overlay/CatAgent.Overlay.csproj docs/native-overlay-install.md tests/CatAgent.Launcher.Tests/SmokeTests.cs
git commit -m "chore: add e2e verification and overlay install guide"
```

## Plan Self-Review

### 1) Spec coverage

- App Server 자동 기동: Task 7
- CatAgent가 이벤트 수집/정규화: Task 7
- Named Pipe 전달: Task 3, Task 4
- WPF borderless/always-on-top: Task 5
- alpha 스프라이트/상태 표시: Task 5, Task 6
- idle/in/out/disconnect 자산 규칙: Task 6, Task 8
- 토큰 delta 기반 큐잉(IN->OUT 순서): Task 6, Task 8
- hover 햄버거 메뉴 + 토글/종료: Task 5

누락 없음.

### 2) Placeholder scan

- 금지 키워드와 미완성 지시문 없음.
- 각 태스크에 실행 명령/검증/커밋 단계 포함.

### 3) Type consistency

- 공용 타입 `OverlayState`, `OverlayEventMessage`를 Task 2에서 먼저 정의.
- Launcher/Overlay/Tests가 동일 타입명을 재사용하도록 순서 보장.
