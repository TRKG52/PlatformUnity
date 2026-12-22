using UnityEngine;
namespace DoubleJumpV3
{
    public sealed class GoalFlag : MonoBehaviour
    {
        public PlayerController owner;
        void OnTriggerEnter2D(Collider2D other)
        {
            if(other.gameObject==owner.gameObject) owner.game.Finish(owner);
        }
    }
}
