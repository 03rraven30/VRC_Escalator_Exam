# VRChat 자연형 에스컬레이터 테스트 시스템 작업 지침

## 목적

움직이는 Collider 위에서 플레이어가 밀리거나 튀는 문제를 피하기 위해, 실제 충돌 바닥은 고정하고 보이는 계단만 움직이는 구조로 에스컬레이터를 테스트합니다.

## 기본 구조

```text
EscalatorSystem
├─ EscalatorController
│  ├─ LowerEntryPoint
│  ├─ SlopeStartPoint
│  ├─ SlopeEndPoint
│  └─ UpperExitPoint
├─ StaticCollision
│  ├─ LowerLanding
│  ├─ InclineFloor
│  └─ UpperLanding
├─ PassengerVolume
├─ VisualSteps
│  └─ Step_00 ... Step_27
└─ DebugCanvas
```

## 핵심 원칙

- `StaticCollision` 아래의 바닥 Collider만 실제로 플레이어를 받칩니다.
- `VisualSteps` 아래의 계단에는 Collider를 넣지 않습니다.
- `PassengerVolume` 안에 있는 로컬 플레이어에게만 이동 방향 속도를 보정합니다.
- `TeleportTo`, `Station`, `VRCObjectSync`를 에스컬레이터 이동에 사용하지 않습니다.
- 보이는 계단 위치는 `Networking.GetServerTimeInSeconds()` 기준으로 계산합니다.

## 주요 조정값

`EscalatorController`의 `EscalatorVisualController`:

- `Escalator Speed`: 계단 이동 속도
- `Reverse Direction`: 상행/하행 방향 전환
- `Moving Walkway Mode`: 무빙워크처럼 계단 기울기를 수평 방향 위주로 표시
- `Visual Enabled`: 시각 계단 이동 켜기/끄기
- `Lower Entry Point`, `Slope Start Point`, `Slope End Point`, `Upper Exit Point`: 반복 이동 경로 지점
- `Steps`: 반복 이동할 시각 계단 배열

`PassengerVolume`의 `EscalatorPassengerCarrier`:

- `Carrier Enabled`: 플레이어 운반 켜기/끄기
- `Carry Speed Override`: 0이면 시각 계단 속도 사용, 0보다 크면 별도 운반 속도 사용
- `Carry While Airborne`: 점프 중에도 운반 유지 여부
- `Trigger Grace Seconds`: Trigger 이벤트가 잠깐 끊겨도 유지하는 시간
- `Exit Velocity Fade Seconds`: 나갈 때 속도 제거를 부드럽게 하는 시간
- `Jump Detach Seconds`: 점프 입력 후 운반을 잠시 무시하는 시간
- `Maximum Carry Speed`: 운반 속도 상한
- `Include Vertical Carry`: 경사 방향의 위/아래 성분 포함 여부

## 권장 기본값

- `Escalator Speed`: 0.55
- `Carrier Enabled`: On
- `Carry Speed Override`: 0
- `Carry While Airborne`: Off
- `Maximum Carry Speed`: 1.25
- `Include Vertical Carry`: On

떨림이 있으면 먼저 `Escalator Speed`를 0.35~0.45로 낮추고, 그래도 어색하면 `Include Vertical Carry`를 Off로 바꿔 비교합니다.
