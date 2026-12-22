using UnityEngine;

namespace DoubleJumpV3
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        public DualGameManager game;
        [SerializeField] float moveSpeed=5, jumpForce=10, gravity=2.5f, fall=1.6f;
        [SerializeField,Range(0,1)] float cut=.35f;
        [SerializeField,Min(0)] float coyote=.08f, buffer=.08f;
        readonly ContactPoint2D[] contacts=new ContactPoint2D[16];
        Rigidbody2D body;
        float jumpAge, grace, pending, floorY, peak, flight, originX, originY;
        bool held, rising, measuring;
        public bool Arrived {get; private set;}
        public bool diagnostics;

        public void ResetAt(Vector3 point)
        {
            body=GetComponent<Rigidbody2D>();
            body.simulated=false;
            transform.position=point;
            body.position=point;
            body.linearVelocity=Vector2.zero;
            body.gravityScale=gravity;
            floorY=point.y;
            grace=pending=-1;
            Arrived=held=rising=measuring=false;
            body.simulated=true;
            body.WakeUp();
        }

        public void Freeze(bool arrived)
        {
            Arrived=arrived;
            body.linearVelocity=Vector2.zero;
            body.simulated=false;
        }

        public void Step(float axis,bool down,bool up)
        {
            if(Arrived) return;
            if(body.position.y<floorY-(game.autoRun ? .65f : 5f)){ game.Die(this); return; }
            float dt=Time.fixedDeltaTime;
            Vector2 v=body.linearVelocity;
            bool grounded=false;
            int count=body.GetContacts(contacts);
            for(int i=0;i<count;i++)
            {
                var hit=contacts[i];
                if(!hit.collider.CompareTag("Ground")) continue;
                if(hit.normal.y>.65f && v.y<=.05f) grounded=true;
                if(Mathf.Abs(hit.normal.x)>.9f && hit.normal.x*axis<0)
                {
                    axis=0;
                    if(diagnostics) Debug.Log($"Wall vy={v.y:F3}");
                }
            }
            if(measuring)
            {
                flight+=dt;
                peak=Mathf.Max(peak,body.position.y-originY);
                if(grounded)
                {
                    if(diagnostics) Debug.Log($"{name} height={peak:F3} time={flight:F2} dx={body.position.x-originX:F2}");
                    measuring=false;
                    if(game.effects) game.effects.Bounce(this,false);
                }
            }
            grace=grounded ? coyote : grace-dt;
            pending=down ? buffer : pending-dt;
            if(down) held=true;
            if(up) held=false;
            v.x=axis*(game.autoRun ? game.Speed : moveSpeed);
            if(grace>=0 && pending>=0)
            {
                pending=grace=-1;
                v.y=jumpForce;
                rising=measuring=true;
                if(game.effects) game.effects.Bounce(this,true);
                originX=body.position.x;
                originY=body.position.y;
                peak=flight=jumpAge=0;
            }
            // 착지 전에 버튼을 뗀 버퍼 점프도 한 번만 감속한다.
            if(rising && !held && v.y>0 && (!game.autoRun || jumpAge>=.059f))
            {
                v.y*=cut;
                rising=false;
            }
            jumpAge+=dt;
            if(v.y<=0) rising=false;
            body.gravityScale=gravity*(v.y<0 ? fall : 1);
            body.linearVelocity=v;
        }
    }
}
