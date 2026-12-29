using UnityEngine;

namespace Ember500
{
    public sealed class DuelActor : MonoBehaviour
    {
        public const float AttackTime = .62f;
        public EmberRig rig;
        public bool monster;
        [Min(1)] public int maxHP = 100;
        [Min(1)] public int damage = 25;
        [Min(.1f)] public float speed = 4.5f;
        [Min(1)] public float reach = 2.65f;
        [SerializeField] Motion state;
        public Motion State => state;
        public int HP { get; private set; }
        public float X => transform.position.x;
        public bool Dead => state == Motion.Death;
        int facing;
        float age, cooldown;
        bool struck;

        public void ResetActor(float x, int direction)
        {
            transform.position = Vector3.right*x;
            facing = direction;
            HP = maxHP;
            cooldown = monster ? .6f : 0;
            Enter(Motion.Idle);
            rig.Pose(state,0,0,facing);
        }

        void Enter(Motion next)
        {
            state = next;
            age = 0;
            struck = false;
        }

        public void Tick(DuelActor other, float axis, bool attack, float dt)
        {
            age += dt;
            cooldown -= dt;
            if (Dead) return;
            if (state == Motion.Hit && age < .24f) return;
            float dx = other.X-X;
            if (state == Motion.Attack)
            {
                if (!struck && age >= AttackTime*.46f)
                {
                    struck = true;
                    if (!other.Dead && dx*facing>0 && Mathf.Abs(dx)<=reach)
                        other.TakeDamage(damage,facing);
                }
                if (age<AttackTime) return;
                Enter(Motion.Idle);
            }
            if (monster)
            {
                facing = dx>=0 ? 1 : -1;
                axis = !other.Dead && Mathf.Abs(dx)>reach-.26f ? facing : 0;
                attack = !other.Dead && axis==0;
            }
            if (Mathf.Abs(axis)>.1f) facing = axis>0 ? 1 : -1;
            if (attack && cooldown<=0)
            {
                Enter(Motion.Attack);
                cooldown = monster ? 1.48f : AttackTime;
                return;
            }
            float next = Mathf.Clamp(X+axis*speed*dt,-6,6);
            if (dx>0) next=Mathf.Min(next,other.X-1.08f);
            else next=Mathf.Max(next,other.X+1.08f);
            Motion move = Mathf.Abs(next-X)>.0001f ? Motion.Walk : Motion.Idle;
            if (state!=move) Enter(move);
            transform.position = Vector3.right*next;
        }

        void TakeDamage(int amount,int direction)
        {
            HP = Mathf.Max(0,HP-amount);
            transform.position = Vector3.right*Mathf.Clamp(X+direction*.42f,-6,6);
            Enter(HP==0 ? Motion.Death : Motion.Hit);
        }

        public void DrawPose() => rig.Pose(state,age,Time.time,facing);
    }
}
