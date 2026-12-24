using UnityEngine;

[CreateAssetMenu(fileName = "NewPilotData", menuName = "2D Airplane/Pilot Data")]
public class PilotData : ScriptableObject
{
    [Header("조종사 정보")]
    public string pilotName = "신입 조종사";
    [TextArea] public string description = "균형 잡힌 기본 능력을 가진 조종사입니다.";

    [Header("비행기 보정 배율")]
    public float accelMultiplier = 1.0f;   // 가속도 배율
    public float pitchMultiplier = 1.0f;   // 회전력 배율
    public float scoreMultiplier = 1.0f;   // 코인 점수 배율
    public int maxHealth = 2;              // 최대 내구도(충돌 허용 횟수)
}
