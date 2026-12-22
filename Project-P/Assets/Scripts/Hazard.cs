using UnityEngine;
namespace DoubleJumpV3
{
    public sealed class Hazard : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            if(other.TryGetComponent<PlayerController>(out var p)) p.game.Die(p);
        }
    }
}
