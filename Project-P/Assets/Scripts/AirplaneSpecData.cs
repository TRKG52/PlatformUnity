using UnityEngine;

[CreateAssetMenu(fileName = "NewAirplaneSpec", menuName = "2D Airplane/Airplane Spec Data")]
public class AirplaneSpecData : ScriptableObject
{
    [Header("기종 정보")]
    public string airplaneName = "기본 기체";

    [Header("속도 및 가감속 제원")]
    public float maxSpeed = 25f;          // 최고 속도
    public float acceleration = 10f;      // 가속도 (Space Hold)
    public float deceleration = 4f;       // 자연 감속도

    [Header("이륙 및 공중 제어 제원")]
    public float takeoffSpeed = 12f;      // 이륙 가능 최소 속도
    public float liftForce = 18f;         // 양력 (뜨는 힘)
    public float pitchSpeed = 90f;        // 공중 회전 속도
    public float gravityScale = 1.5f;     // 기체 중력 배율
}
