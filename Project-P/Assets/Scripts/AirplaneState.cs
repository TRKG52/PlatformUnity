using UnityEngine;

[System.Serializable]
public class AirplaneState
{
    public float currentSpeed;
    public float currentAltitude;
    public float currentFuel;
    public float maxFuel;
    public int currentHealth;
    public bool isFlying;
    public float boostTimer;
    public int nearMissCombo;

    public void Reset(int maxHealth, float initialMaxFuel)
    {
        currentSpeed = 0f;
        currentAltitude = 0f;
        maxFuel = initialMaxFuel;
        currentFuel = initialMaxFuel;
        currentHealth = maxHealth;
        isFlying = false;
        boostTimer = 0f;
        nearMissCombo = 0;
    }
}
