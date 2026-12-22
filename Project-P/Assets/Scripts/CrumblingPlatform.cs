using UnityEngine;
namespace DoubleJumpV3
{
    public sealed class CrumblingPlatform : MonoBehaviour
    {
        public float delay=.7f;
        float timer;
        bool armed;
        void OnEnable()
        {
            armed=false;
            GetComponent<BoxCollider2D>().enabled=true;
            GetComponent<SpriteRenderer>().enabled=true;
        }
        void OnCollisionEnter2D(Collision2D hit)
        {
            if(armed || !hit.gameObject.TryGetComponent<PlayerController>(out _)) return;
            for(int i=0;i<hit.contactCount;i++)
                if(hit.GetContact(i).normal.y<-.65f){armed=true; timer=delay; return;}
        }
        void FixedUpdate()
        {
            if(!armed) return;
            timer-=Time.fixedDeltaTime;
            GetComponent<SpriteRenderer>().enabled=timer<=0 ? false : Mathf.Repeat(timer,.15f)<.11f;
            if(timer<=0){GetComponent<BoxCollider2D>().enabled=false; armed=false;}
        }
    }
}
