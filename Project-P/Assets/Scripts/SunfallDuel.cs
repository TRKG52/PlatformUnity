using UnityEngine;
using UnityEngine.InputSystem;
namespace Sunfall
{
public sealed class SunfallDuel : MonoBehaviour
{
    public Camera cam;
    public Transform knight,front,back,sword,dragon,wing,head,muzzle,claw;
    public Transform warn,fire,core,rock,spark;
    enum Pattern { Rest, Talon, Breath, Meteor, Awaken }
    enum Motion { Idle,Walk,Attack,Hit,Death }
    Pattern action;
    Motion state;
    InputAction move,slash,jump,dash,reset;
    float x,y,vy,dir,age,wait,swing,stun,immune,evade,cool,flash,end,mark,step,buffer;
    int hp,boss,turn;
    bool rage,spent,landed;
    MeshRenderer[] scales,armour;
    MaterialPropertyBlock props;
    const float Edge=1.1f, Reach=-.45f;
    float Delay => action==Pattern.Talon ? 0.73f:action==Pattern.Meteor ? 0.94f:1.04f;
    void Awake(){
        props = new MaterialPropertyBlock();
        move=new InputAction("Move",InputActionType.Value);
        move.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/a").With("Positive","<Keyboard>/d");
        move.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/leftArrow").With("Positive","<Keyboard>/rightArrow");
        slash=new InputAction("Slash",InputActionType.Button,"<Keyboard>/j");
        slash.AddBinding("<Mouse>/leftButton");
        jump=new InputAction("Jump",InputActionType.Button,"<Keyboard>/space");
        dash=new InputAction("Dodge",InputActionType.Button,"<Keyboard>/leftShift");
        reset=new InputAction("Restart",InputActionType.Button,"<Keyboard>/r");
        scales=dragon.GetComponentsInChildren<MeshRenderer>();
        armour=knight.GetComponentsInChildren<MeshRenderer>();
        Restart();
    }
    void OnEnable(){move.Enable();slash.Enable();jump.Enable();dash.Enable();reset.Enable();}
    void OnDisable(){move.Disable();slash.Disable();jump.Disable();dash.Disable();reset.Disable();}
    void OnDestroy(){move.Dispose();slash.Dispose();jump.Dispose();dash.Dispose();reset.Dispose();}
    void Restart(){
        hp=100;boss=600;x=-5;dir=1;turn=0;rage=false;
        y=vy=age=swing=stun=immune=evade=cool=flash=end=step=buffer=0;
        action=Pattern.Rest;wait=1.65f;state=Motion.Idle;
        landed=spent=false;
    }
    void Begin(Pattern next){
        action=next;age=0;spent=false;mark=x;
    }
    void Hurt(int amount){
        if(immune>0||hp==0)return;
        hp=Mathf.Max(0,hp-amount);
        stun=.28f;immune=.83f;swing=0;buffer=0;x=Mathf.Max(-9,x-.72f);
    }
    void Hero(float dt){
        float axis=move.ReadValue<float>();
        stun-=dt;immune-=dt;evade-=dt;cool-=dt;buffer-=dt;
        if(slash.WasPressedThisFrame())buffer=.14f;
        if(stun<=0 && evade<=0){
            if(jump.WasPressedThisFrame()&&y<=0)vy=10.8f;
            if(dash.WasPressedThisFrame()&&cool<=0){
                dir=axis==0?-1:Mathf.Sign(axis);evade=.18f;immune=.34f;cool=.92f;swing=buffer=0;
            }
            else if(swing<=0){
                if(buffer>0){dir=1;swing=.46f;landed=false;buffer=0;}
                else if(axis!=0){dir=Mathf.Sign(axis);x+=axis*5.9f*dt;step+=dt*13;}
            }
        }
        if(evade>0)x+=dir*dt*14;
        x=Mathf.Clamp(x,-9,Edge);
        vy-=26*dt;y=Mathf.Max(0,y+vy*dt);if(y==0)vy=0;
        if(swing>0){
            swing-=dt;
            if(!landed&&swing<=.26f){
                landed=true;
                if(x>=Reach && action!=Pattern.Awaken){
                    boss=Mathf.Max(0,boss-(y>1.18f?75:50));flash=.14f;
                    if(boss>0&&boss<=300&&!rage){rage=true;turn=0;Begin(Pattern.Awaken);}
                }
            }
        }
        state=stun>0?Motion.Hit:swing>0?Motion.Attack:axis!=0||evade>0?Motion.Walk:Motion.Idle;
    }
    void Enemy(float dt){
        age+=dt;
        if(action==Pattern.Rest){
            if(age>=wait){
                Pattern next;
                if(rage){
                    int index=turn++%3;
                    next=index==0?Pattern.Breath:index==1?Pattern.Meteor:Pattern.Talon;
                }else next=x< -2?Pattern.Meteor:Pattern.Talon;
                Begin(next);
            }
            return;
        }
        if(action==Pattern.Awaken){
            if(age>1.12f){Begin(Pattern.Rest);wait=.48f;}
            return;
        }
        float u=age-Delay;
        if(!spent&&u>=0){
            spent=true;
            if(action==Pattern.Talon&&x>=-2&&y<1.52f)Hurt(24);
            if(action==Pattern.Breath&&y<1.22f)Hurt(32);
            if(action==Pattern.Meteor&&Mathf.Abs(x-mark)<=1.24f)Hurt(28);
        }
        if(u>.42f){Begin(Pattern.Rest);wait=rage ? 0.65f:1.04f;}
    }
    static void Rotate(Transform t,float a)=>t.localRotation=Quaternion.Euler(0,0,a);
    static void Box(Transform t,float x,float y,float w,float h,float angle=0){
        t.gameObject.SetActive(true);t.position=new Vector3(x,y,0);
        t.localScale=new Vector3(w,h,1);Rotate(t,angle);
    }
    void Tint(MeshRenderer[] parts,float pulse,bool red){
        // Restore the non-serialized block after an editor script reload.
        if (props == null) props = new MaterialPropertyBlock();
        props.SetFloat("_Flash",Mathf.Clamp01(pulse));
        props.SetColor("_Tint",red?new Color(1,.53f,.41f):Color.white);
        if (parts == null) return;
        foreach (var part in parts)
        {
            if (part != null) part.SetPropertyBlock(props);
        }
    }
    void Draw(){
        float now=Time.time;
        float fall=Mathf.SmoothStep(0,1,end/.78f);
        float walk=state==Motion.Walk?Mathf.Sin(step):0;
        knight.position=new Vector3(x,y+(hp==0 ? 0.34f*fall:0),0);
        knight.localScale=new Vector3(dir,1,1);
        Rotate(knight,hp==0?88*fall:stun>0?16:evade>0?-20:0);
        Rotate(front,walk*36);Rotate(back,-walk*36);
        float t=1-Mathf.Clamp01(swing/.46f);
        float cut= Mathf.SmoothStep(0,1,t/.29f)*88-Mathf.SmoothStep(0,1,(t-.29f)/.22f)*133+Mathf.SmoothStep(0,1,(t-.52f)/.48f)*45;
        Rotate(sword,26+cut+walk*9);
        Tint(armour,stun*2+(immune>0 ? 0.19f:0),false);
        Tint(scales,flash*5+(action==Pattern.Awaken ? 0.25f+.21f*Mathf.Sin(now*18):0),rage);
        dragon.localScale=new Vector3(1,boss==0?1-.87f*fall:1,1);
        float u=age-Delay;
        float wind=Mathf.Clamp01(age/Delay);
        float hit=Mathf.Clamp01(1-Mathf.Abs(u)*4);
        Rotate(wing,Mathf.Sin(now*2.4f)*3+(action==Pattern.Awaken?wind*9:0));
        Rotate(head,Mathf.Sin(now*2)*2+(action==Pattern.Breath?wind*24*(1-Mathf.Clamp01(u*3)):0)-flash*41);
        Rotate(claw,action==Pattern.Talon?42*wind*(1-hit)-54*hit:0);
        warn.gameObject.SetActive(false);fire.gameObject.SetActive(false);
        core.gameObject.SetActive(false);rock.gameObject.SetActive(false);spark.gameObject.SetActive(false);
        if(flash>0)Box(spark,x+1.43f,y+1.22f,1.37f,flash,53);
        if(hp==0||boss==0||action==Pattern.Rest||action==Pattern.Awaken)return;
        float mid=action==Pattern.Meteor?mark:action==Pattern.Talon?-.45f:-3.95f;
        float width=action==Pattern.Meteor?2.48f:action==Pattern.Talon?3.1f:10.1f;
        if(u<0)Box(warn,mid,.09f,width,.07f+.16f*wind);
        if(action==Pattern.Meteor&&u<0)Box(rock,mark,.55f+7*(1-wind*wind),.87f,.87f,now*220);
        if(action==Pattern.Breath&&u<0)Box(core,muzzle.position.x,muzzle.position.y,wind*.57f,wind*.57f,now*180);
        if(u>=0&&u<.26f){
            float f=1-u/.26f;
            if(action==Pattern.Breath){
                var a=muzzle.position;var b=new Vector3(1.1f,.59f,0);
                Box(rock,(a.x+b.x)/2,(a.y+b.y)/2,Vector3.Distance(a,b),.47f*f,Mathf.Atan2(a.y-b.y,a.x-b.x)*Mathf.Rad2Deg);
            }
            float h=action==Pattern.Meteor?7.5f:action==Pattern.Talon?1.52f:1.22f;
            Box(fire,mid,h*.5f,width,h*f);
            Box(core,mid,h*.5f,width*.97f,h*f*.42f);
        }
    }
    void Update(){
        if(reset.WasPressedThisFrame())Restart();
        cam.orthographicSize=Mathf.Max(5.45f,10.5f/cam.aspect);
        float dt=Mathf.Min(.05f,Time.deltaTime);flash=Mathf.Max(0,flash-dt);
        if(hp>0&&boss>0){Hero(dt);if(boss>0)Enemy(dt);}
        else{
            end+=dt;
            y=Mathf.Max(0,y-dt*6);swing=stun=immune=evade=0;
            state=hp==0?Motion.Death:Motion.Idle;
        }
        Draw();
    }
    static void Bar(float left,float pct,Color tint,string title){
        GUI.color=new Color(.2f,.16f,.25f);GUI.DrawTexture(new Rect(left,63,450,10),Texture2D.whiteTexture);
        GUI.color=tint;GUI.DrawTexture(new Rect(left,63,pct*450,10),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.Label(new Rect(left,28,460,32),title,new GUIStyle(GUI.skin.label){fontSize=19});
    }
    void OnGUI(){
        var old=GUI.matrix;
        float scale=Screen.width/1280f;
        GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        float h=Screen.height/scale;
        Bar(48,hp/100f,Color.cyan,$"KNIGHT    {hp}    /    {state}");
        Bar(782,boss/600f,new Color(1,.55f,.22f),$"AUREX    {boss}    /    PHASE {(rage?2:1)}");
        var style=new GUIStyle(GUI.skin.label){fontSize=20,alignment=TextAnchor.MiddleCenter};
        string cue=action==Pattern.Rest?(x>=Reach?"IN RANGE":"CLOSE IN"):action==Pattern.Awaken?"ENRAGED  /  GUARDED":action==Pattern.Meteor?"METEOR  /  MOVE":action==Pattern.Breath?"FIRE  /  JUMP":"CLAW  /  EVADE";
        if(hp==0||boss==0){cue=hp==0?"DEFEAT    /    R":"VICTORY    /    R";style.fontSize=36;}
        GUI.Label(new Rect(0,88,1280,57),cue,style);
        style.fontSize=17;
        GUI.Label(new Rect(0,h-59,1280,38),"A D   Move        J / LMB   Slash        Space   Jump        Shift   "+(cool>0?"Recover":"Dodge")+"        R   Reset",style);
        GUI.matrix=old;
    }
}
}
