# 유니티 AI 요청할 때 알아두면 좋은 프롬프트

## 입력 
- 플레이어 입력을 구현할 때는 뉴인풋시스템으로 만들어라 

### 인풋 시스템 
- 유니티는 오랜기간 기능이 추가되어서 없어진 기능과 없어질 기능들이 많음 
- 과거의 유니티는 입력을 input. ~ 인풋 클래스를 사용해서 입력을 관리했다 . 
- New InputSystem 만들고 Unity6.0 기본으로 New InputSystem을 사용하게 만들어졌다. 

## 데이터
- 유니티 데이터 ScriptableObject 만들어라 


## 에디터 코드 자주 발생하는 문제 해결방법 

- error CS1010 : Newline in constant 발생 안하게 만들어줘.



## Script
- monoBehaviour : 게임 오브젝트에 컴포넌트를 붙일수 있게 하는 기능 
- 하나의 클래스 안에 MonoBehaviour 클래스가 2이상 있으면 유니티가 이 코드를 읽을떄 경고를 발생한다
- XXXX script reference null missing  

## UI 
- NewInputSystem 만들어라
- 한글이 기본폰트가 아닙니다. Text(legacy)만든다
    - 1> TextMeshprougui로 만드세요
    - 2> 오브젝트 - 컴포넌트 상세 설명서를 구성해라 
        - 한글이 ㅁㅁㅁㅁ로 나옵니다
        - TMP - Resources - Font를 한글로 변경  