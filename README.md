# Rhythm Hero

리듬에 맞춰 전투하는 픽셀 액션 게임을 구상하고 있는 Unity 프로젝트입니다. 현재 저장소에는 Unity 프로젝트의 시작 구성과 **BEATBLADE** 웹 콘셉트, 리오(Rio) 캐릭터 애니메이션 시안이 들어 있습니다.

## 현재까지 작업한 내용

- Unity `6000.6.12f1` 프로젝트와 기본 `SampleScene`을 구성했습니다.
- Unity Input System 패키지와 입력 액션 에셋을 포함하고, 플레이어 스크립트에서 키보드 이동과 점프를 처리합니다.
- 좌클릭으로 마우스 방향에 기본 근접 공격을 합니다. 공격 가능한 적은 `IDamageable`을 구현해 피해를 받을 수 있습니다.
- Unity의 리오는 `Assets/Resources/RioAnimations`의 128×112 스프라이트를 사용합니다. 아래로 이동할 때는 마지막 좌우 이동 방향의 걷기 애니메이션을 재생하며, 좌우 이동 전에는 오른쪽 걷기를 사용합니다. 점프·기본 공격·리듬 입력·스킬 발동·포션 사용·피격·사망에도 각 동작을 재생합니다.
- Z/X/C 세 스킬 입력과 쿨타임 HUD, T 회복 포션, E 보관함, 하단 체력 HUD를 추가했습니다.
- 리듬 액션 게임의 전투 화면과 캐릭터 정보를 보여주는 웹 콘셉트 페이지를 `Design/index.html`에 만들었습니다.
- 리오 픽셀 캐릭터의 대기, 비트 동작, 걷기, 달리기, 공격, 피격, 승리 애니메이션 스프라이트 시트를 준비했습니다. 각 동작은 앞·뒤·좌·우 방향을 포함합니다.
- `Design/Player`에 애니메이션 미리보기 페이지와 시트 생성 도구를 추가했습니다.

## 프로젝트 구성

| 경로 | 내용 |
| --- | --- |
| `Assets/Scenes/SampleScene.unity` | Unity 시작 씬 |
| `Assets/Scripts/PlayerMovementController.cs` | 플레이어 이동과 점프 제어 |
| `Assets/Scripts/PlayerAttackController.cs` | 좌클릭 기본 공격과 피해 판정 |
| `Assets/Scripts/RioAnimationController.cs` | 방향과 플레이어 동작에 맞춰 리오 애니메이션 재생 |
| `Assets/Resources/RioAnimations/` | Unity에서 사용하는 Rio 스프라이트 시트 |
| `Assets/Sprites/Rio.png` | 씬에서 사용하는 리오 캐릭터 이미지 |
| `Assets/InputSystem_Actions.inputactions` | Unity Input System 액션 에셋 |
| `Packages/manifest.json` | Unity 패키지 의존성 |
| `ProjectSettings/` | Unity 프로젝트 설정 |
| `Design/index.html` | BEATBLADE 게임 화면 웹 콘셉트 |
| `Design/Player/index.html` | 리오 캐릭터 애니메이션 미리보기 |
| `Design/Player/animation-manifest.json` | 스프라이트 시트 프레임·방향·재생 속도 정보 |
| `Design/Player/assets/animations/` | 방향별 픽셀 애니메이션 PNG 시트 |
| `Design/Player/tools/export-sprites.mjs` | 캐릭터 애니메이션 시트 생성 스크립트 |

## 실행 방법

### Unity 프로젝트

Unity Hub에서 이 저장소 폴더를 프로젝트로 추가하고 Unity `6000.6.12f1`로 엽니다. `Assets/Scenes/SampleScene.unity`를 열고 Play를 누른 다음 Game 뷰를 클릭해 키보드 입력을 활성화하면 리오를 조작할 수 있습니다.

| 키 | 동작 |
| --- | --- |
| A | 뒤로 이동 |
| D | 앞으로 이동 |
| W | 위로 이동 |
| S | 아래로 이동 |
| Space | 점프 |
| 마우스 좌클릭 | 마우스 방향으로 기본 공격 (피해 20) |
| 마우스 우클릭 | 마우스 방향으로 음표 발사 (피해 15, 쿨타임 0.5초, 리듬 입력 없음) |
| Z / X / C | 장착 스킬 1 / 2 / 3의 리듬 시작 |
| R / F / V | 판정선이 표시된 키에 닿을 때 입력 |
| T | 체력이 낮을 때 회복 포션 사용 (35 회복, 시작 수량 3개) |
| E | 보관함 열기 / 닫기 |

화면 오른쪽 아래에는 스킬 슬롯 3개와 Z/X/C 키가 표시됩니다. 세 슬롯은 비어 있는 상태로 시작합니다. 화면 아래 가운데에는 체력 바와 포션 아이콘·수량이 표시됩니다.

시작 씬은 네온 옥상 타일 팔레트로 만든 전투 맵입니다. 네 방향의 옥상 경계 타일에 충돌 영역이 있어 맵 밖으로 나갈 수 없습니다.

옥상의 싱크 드론은 체력이 50이며, 리오가 가까이 오면 2초마다 피해 20의 레이저를 발사합니다. 드론 머리 위의 빨간 막대에 남은 체력이 표시됩니다.

옥상 네 구석에는 드론 소환 앵커가 있습니다. 리오가 가까이 가면 활성화 애니메이션 뒤에 드론이 한 대 나오고, 드론을 처치한 뒤 약 6초가 지나면 앵커가 다시 소환할 수 있습니다.

모든 스킬은 최대 3초 동안 R/F/V 리듬 판정을 거칩니다. WASD는 리듬 도중에도 이동에 사용할 수 있으며 입력 판정에 포함되지 않습니다. 등급은 일반, 희귀, 초희귀, 영웅, 전설, 신화 순서이며, 입력 횟수는 각각 3, 4, 5, 6, 7, 8회입니다. 높은 등급일수록 판정 시간이 짧습니다. 리듬을 완료해 스킬이 발동하면 쿨타임이 시작됩니다.

E를 누르면 중앙 보관함 창이 열립니다. 보관함 탭에는 장착 중인 스킬과 포션, 비어 있는 24칸 저장 슬롯이 표시되며, 스킬·장비·설정 탭은 이동할 수 있지만 현재 내용은 비어 있습니다.

### 웹 콘셉트 페이지

브라우저에서 `Design/index.html`을 엽니다. 캐릭터 애니메이션 미리보기는 `Design/Player/README.md`의 안내를 참고해 `Design/Player` 폴더를 로컬 HTTP 서버로 제공한 뒤 `index.html`에 접속합니다.

## 개발 상태

현재 Unity 씬에는 이동, 점프, 근접 공격, 음표 발사, 스킬 리듬 판정, 싱크 드론 전투가 구현되어 있습니다. 무기별 공격과 레벨 진행은 아직 구현 전입니다.

HUD UI는 `SampleScene`의 `PlayerHUD` Canvas 계층에서 직접 수정할 수 있습니다. `PlayerHudController`는 체력·포션·스킬 표시값과 인벤토리 상태만 갱신합니다.
