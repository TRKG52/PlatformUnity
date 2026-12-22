using UnityEngine;

namespace DoubleJumpV3
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class RunnerEffects : MonoBehaviour
    {
        [Range(0,1)] public float volume=.32f;
        [Range(0,1)] public float intensity=.85f;
        DualGameManager game;
        AudioSource audioOut;
        readonly AudioClip[] tones=new AudioClip[6];
        readonly SpriteRenderer[] looks=new SpriteRenderer[2];
        readonly float[] stretch=new float[2];
        readonly float[] lastSound=new float[6];
        readonly SpriteRenderer[] bits=new SpriteRenderer[96];
        readonly Vector3[] motion=new Vector3[96];
        readonly float[] life=new float[96];
        float trail,flash;
        Color flashColor;
        int cursor;

        void Awake()
        {
            game=GetComponent<DualGameManager>();
            audioOut=GetComponent<AudioSource>();
            audioOut.spatialBlend=0;
            for(int i=0;i<2;i++)
            {
                var original=game.players[i].GetComponent<SpriteRenderer>();
                var face=NewSprite("Runner Visual",original.transform,original.sprite);
                face.color=original.color;
                face.sortingOrder=3;
                original.enabled=false;
                looks[i]=face;
            }
            for(int i=0;i<bits.Length;i++)
            {
                bits[i]=NewSprite("Spark",transform,looks[0].sprite);
                bits[i].sortingOrder=2;
                bits[i].enabled=false;
            }
            tones[0]=Tone(310,720,.105f);
            tones[1]=Tone(155,65,.07f);
            tones[2]=Tone(740,1320,.18f);
            tones[3]=Tone(255,42,.22f);
            tones[4]=Tone(520,1040,.23f);
            tones[5]=Tone(660,1560,.38f);
        }

        static SpriteRenderer NewSprite(string label,Transform parent,Sprite sprite)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            return sr;
        }

        static AudioClip Tone(float from,float to,float duration)
        {
            const int hz=22050;
            var samples=new float[(int)(duration*hz)];
            float phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/samples.Length;
                phase+=Mathf.Lerp(from,to,t)*Mathf.PI*2/hz;
                samples[i]=Mathf.Sin(phase)*Mathf.Min(1,t*28)*(1-t)*(1-t)*.65f;
            }
            var clip=AudioClip.Create("Relay cue",samples.Length,1,hz,false);
            clip.SetData(samples,0);
            return clip;
        }
        void OnDestroy(){foreach(var clip in tones) if(clip) Destroy(clip);}
        void Play(int id)
        {
            if(lastSound[id]>Time.unscaledTime || volume<=0) return;
            lastSound[id]=Time.unscaledTime+.045f;
            audioOut.PlayOneShot(tones[id],volume);
        }

        void Burst(Vector3 at,Color color,int count,bool dust=false)
        {
            if(intensity<=0) return;
            for(int j=0;j<count;j++)
            {
                int i=cursor++%bits.Length;
                float a=i*2.4f;
                var v=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                if(dust) v=new Vector3(-1.6f,Mathf.Abs(v.y)*.65f,0);
                motion[i]=v*(1.8f+i%5*.7f);
                life[i]=dust ? .14f : .29f;
                bits[i].enabled=true;
                bits[i].color=color;
                bits[i].transform.position=at;
                bits[i].transform.localRotation=Quaternion.Euler(0,0,dust?0:i*37);
                bits[i].transform.localScale=(dust ? new Vector3(.26f,.065f,1) : new Vector3(.115f,.115f,1))*intensity;
            }
        }
        public void ResetLook()
        {
            for(int i=0;i<2;i++)
            {
                looks[i].enabled=true;
                stretch[i]=0;
            }
            for(int i=0;i<bits.Length;i++){life[i]=0;bits[i].enabled=false;}
        }
        public void Bounce(PlayerController p,bool jump)
        {
            int i=p==game.players[0]?0:1;
            stretch[i]=jump ? .21f : -.24f;
            Burst(p.transform.position+Vector3.down*.44f,looks[i].color,jump?5:8,true);
            Play(jump?0:1);
        }
        public void Crash(PlayerController p)
        {
            Play(3);
            int i=p==game.players[0]?0:1;
            if(intensity>0) looks[i].enabled=false;
            Burst(p.transform.position,looks[i].color,24);
            flash=.21f;
            flashColor=new Color(1,.23f,.3f);
        }
        public void Unlock(Vector3 key,Vector3 gate,Color tint)
        {
            Burst(key,tint,10);
            Burst(gate,tint,16);
            Play(2);
            flash=.14f;
            flashColor=tint;
        }
        public void Celebrate(bool finish)
        {
            Play(finish?5:4);
            foreach(var p in game.players) Burst(p.transform.position,Color.cyan,finish?26:12);
            flash=.22f;
            flashColor=Color.cyan;
        }
        void LateUpdate()
        {
            float dt=Time.deltaTime;
            trail-=dt;
            flash=Mathf.Max(0,flash-dt);
            for(int i=0;i<2;i++)
            {
                float s=stretch[i]*intensity;
                looks[i].transform.localScale=new Vector3(1-s*.7f,1+s,1);
                looks[i].transform.localPosition=Vector3.up*(s*.5f);
                stretch[i]=Mathf.MoveTowards(stretch[i],0,dt*1.85f);
                if(trail<=0 && game.Running && !game.players[i].Arrived)
                    Burst(looks[i].transform.position+new Vector3(-.46f,-.25f,0),looks[i].color,1,true);
            }
            if(trail<=0) trail=.35f/Mathf.Max(1,game.Speed);
            for(int i=0;i<bits.Length;i++)
            {
                if(!bits[i].enabled) continue;
                life[i]-=dt;
                if(life[i]<=0){bits[i].enabled=false;continue;}
                bits[i].transform.position+=motion[i]*dt;
                motion[i].y-=7*dt;
                var color=bits[i].color;
                color.a=Mathf.Clamp01(life[i]*7);
                bits[i].color=color;
            }
        }
        void OnGUI()
        {
            if(flash<=0 || intensity<=0) return;
            var old=GUI.color;
            GUI.color=flashColor;
            float w=flash*40*intensity;
            GUI.DrawTexture(new Rect(0,0,Screen.width,w),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,Screen.height-w,Screen.width,w),Texture2D.whiteTexture);
            GUI.color=old;
        }
    }
}
