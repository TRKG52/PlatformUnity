# 모바일 목업 · 스토어 스크린샷 템플릿 (mobile-mockup-template)

UI로 하는 모바일 게임의 **타이틀 · 플레이 · 상점** 세 장면을 설계하고, 유니티 **Simulator**에서 해상도별 PNG로 저장해, Google Play 규격에 맞는 제출 문서까지 만드는 틀입니다.
게임 개념 라이브러리의 **플랫폼 프로그래밍 › UI와 플랫폼 개발**의 두 실습 페이지와 함께 씁니다.

| 순서 | 문서 | 하는 일 | 함께 볼 페이지 |
| --- | --- | --- | --- |
| 1 | `docs/1-platform-design.md` | 출시 플랫폼을 모바일로 확정하고 화면 규칙을 정한다 | 실습: 모바일 목업 세 장면 만들기 |
| 2 | `docs/2-scene-mockup.md` | 장면마다 핵심 세 가지와 UI 수치를 적는다 | 실습: 모바일 목업 세 장면 만들기 |
| 3 | `docs/3-resolution-check.md` | 해상도별 PNG를 나란히 놓고 확인한다 | 실습: 해상도별 캡처와 Google Play 제출 문서 |
| 4 | `docs/4-google-play.md` | 규격에 맞는 그림을 고르고 순서와 설명을 정한다 | 실습: 해상도별 캡처와 Google Play 제출 문서 |

## 들어 있는 것

```text
mobile-mockup-template/
├─ README.md
├─ docs/                     내가 채우는 문서 (제출하는 문서)
│  ├─ 1-platform-design.md
│  ├─ 2-scene-mockup.md
│  ├─ 3-resolution-check.md
│  ├─ 4-google-play.md
│  └─ images/                규격 크기 그대로의 빈 그림. 같은 이름의 PNG로 바뀝니다
│     ├─ mockup/             장면별 목업 3장
│     ├─ check/              확인용: 장면 3 × 화면 4 = 12장   title-1080x2340.png …
│     └─ google-play/        제출용: phone-*.png · tablet-*.png · icon.png · feature-graphic.png
├─ unity/Mockup/             유니티 프로젝트의 Assets에 넣는 폴더
│  ├─ SafeAreaPanel.cs       UI를 안전 영역 안에 둔다
│  ├─ SceneButton.cs         단추로 씬을 옮긴다
│  ├─ Editor/ShotPanel.cs    Simulator에 「PNG 저장」 칸을 더한다
│  └─ Devices/*.device       스토어 규격 화면 두 개 (1080 × 1920, 1440 × 2560)
└─ example/docs/             채운 예시: 가상의 게임 「구름 우체국」
```

## 시작하는 법

1. `docs` 폴더를 유니티 프로젝트의 **맨 위 폴더**(`Assets`와 나란히)에 복사합니다. `Assets` 안에 넣지 않습니다.
2. `unity/Mockup` 폴더를 `Assets` **안에** 복사합니다.
3. 씬 이름은 `Title` · `Play` · `Shop`으로 만듭니다. PNG 이름이 씬 이름에서 나옵니다.
4. Game 뷰를 **Simulator**로 바꾸고 재생한 뒤, Control Panel의 **PNG 저장** 칸에서 단추를 누릅니다.
5. VS Code에서 문서를 열고 <kbd>Ctrl</kbd> + <kbd>Shift</kbd> + <kbd>V</kbd>로 미리보기를 봅니다. 빈 그림이 내 화면으로 바뀌어 있으면 성공입니다.

```text
MyGame/
├─ Assets/
│  └─ Mockup/               ← unity/Mockup
└─ docs/                    ← docs
```

## 파일 이름 규칙

이름은 `ShotPanel`이 정합니다. 문서가 이 이름으로 그림을 찾으므로 바꾸지 않습니다.

| Simulator 화면 | 저장되는 곳 | 예 |
| --- | --- | --- |
| 1080 × 1920 (Store Phone 9x16) | `docs/images/google-play/phone-<장면>.png` | `phone-play.png` |
| 1440 × 2560 (Store Tablet 9x16) | `docs/images/google-play/tablet-<장면>.png` | `tablet-play.png` |
| 그 밖의 화면 | `docs/images/check/<장면>-<폭>x<높이>.png` | `shop-1536x2048.png` |

「꼬리표」 칸에 `combo`라고 적으면 `phone-play-combo.png`처럼 뒤에 붙습니다. 같은 장면을 여러 장 찍을 때 씁니다. 이름이 같은 파일은 덮어씁니다.

## 채운 예시에 대해

- 「구름 우체국」은 편지의 우표를 보고 같은 모양의 우체통을 누르는 가상의 게임입니다.
- 예시의 PNG는 캡처가 아니라 **문서 2의 수치대로 그린 그림**입니다. 구멍과 노치에 가리는 높이(90픽셀)도 예시 값입니다. 내 문서에는 Simulator에서 저장한 PNG를 넣습니다.
- 내 문서는 예시를 고쳐 쓰지 말고 `docs` 폴더를 복사해서 씁니다.

## 알아 둘 것

- 코드는 Unity 6.0(6000.0)의 라이브러리로 **컴파일까지** 확인했습니다. 에디터에서 실행해 보지는 않았으므로, 처음 한 장을 저장한 뒤 칸에 나오는 **저장된 크기**가 기기의 해상도와 같은지 확인하세요.
- 크기가 다르면 `Player Settings ▸ Resolution and Presentation`의 **Render outside safe area**(켬), **Resolution Scaling Mode**(Disabled), **Start in fullscreen mode**(켬)를 봅니다.
- Google Play 규격은 Play Console 고객센터의 「미리보기 애셋을 추가하여 앱 표시하기」에서 확인한 값입니다. 규정은 바뀔 수 있으니 올리기 전에 다시 확인합니다.
- 실제 등록에는 개발자 계정과 심사가 필요합니다. 이 실습은 **제출 문서를 갖추는 데까지** 합니다. 소개 글 · 앱 콘텐츠 신고 · 심사 일정은 `store-page-template`에서 이어 씁니다.
