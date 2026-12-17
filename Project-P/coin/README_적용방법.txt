[유니티 2D 동전 모으기 게임 스크립트 적용 가이드]

1. Unity Hub에서 새 2D 프로젝트를 생성한 뒤, 압축을 푼 4개의 .cs 파일을 Project 창의 Assets 폴더로 드래그합니다.

2. 플레이어 (PlayerActor) 설정
 - Hierarchy 창 우클릭 -> 2D Object -> Sprites -> Circle (또는 Square) 생성 후 이름을 Player로 변경
 - Add Component -> Rigidbody 2D, Circle Collider 2D 추가
 - PlayerActor.cs 스크립트를 Player 오브젝트에 드래그하여 추가

3. 동전 (CoinActor) 설정
 - Hierarchy 창 우클릭 -> 2D Object -> Sprites -> Square (회전이 잘 보이도록 사각형이나 별 모양 추천) 생성 후 이름을 Coin으로 변경
 - Add Component -> Box Collider 2D 추가 후 [Is Trigger] 체크박스 활성화
 - Inspector 상단 Tag 드롭다운 -> Add Tag... -> 'Coin' 태그 생성 후 적용
 - CoinActor.cs 스크립트를 Coin 오브젝트에 드래그하여 추가
 - Ctrl+D로 동전을 여러 개 복사해 맵에 배치

4. 카메라 (CameraActor) 설정
 - Hierarchy 창에서 Main Camera 선택
 - CameraActor.cs 스크립트를 Main Camera에 드래그하여 추가
 - Inspector의 CameraActor 컴포넌트에서 [Target] 칸에 Hierarchy의 Player 오브젝트를 드래그하여 연결

5. 게임 매니저 (GameManager) 설정
 - Hierarchy 창 우클릭 -> Create Empty -> 이름을 GameManager로 변경
 - GameManager.cs 스크립트를 추가 (UI가 없어도 Console 창에서 클리어 로그가 출력됩니다)

※ 참고: Unity 2022 이하 버전에서 'linearVelocity' 컴파일 에러가 발생하면 PlayerActor.cs의 rb.linearVelocity를 rb.velocity로 변경하세요.
