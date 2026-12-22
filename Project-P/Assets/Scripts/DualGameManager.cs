using UnityEngine;
using System.Collections.Generic;
using System.IO;

namespace DoubleJumpV3
{
    public sealed class DualGameManager : MonoBehaviour
    {
        public PlayerController[] players;
        public SharedInputController input;
        public Transform[] starts; // 구간별 위, 아래 순서
        public GameObject[] sections;
        enum State { Playing, Respawning, Cleared }
        State state;
        int stage,deaths,index,run;
        public bool autoRun;
        public RunnerEffects effects;
        [Range(1,5)] public float launchSpeed=2.5f;
        [Range(4,16)] public float acceleration=8;
        [Range(5,5.25f)] public float maxSpeed=5.25f;
        public float Speed {get; private set;}
        float startX;
        public bool Running => state==State.Playing && ready<=0;
        float elapsed,delay,ready;
        int checkpoint;
        CourseProgress course;
        float Travel => Mathf.Min(players[0].transform.position.x-starts[stage*2].position.x,
            players[1].transform.position.x-starts[stage*2+1].position.x);
        public enum Test { Play, Record, ReplayThree }
        public Test mode;
        [Min(1)] public int startMap=1;// Play 모드에서 개별 맵 연습
        [System.Serializable] class Tape
        {
            public float dt;
            public List<SharedInputController.Frame> frames=new List<SharedInputController.Frame>();
        }
        Tape tape=new Tape();
        string PathName=>Path.Combine(Application.persistentDataPath,"DoubleJumpRelay.json");
        void Start()
        {
            if(mode==Test.Play) stage=Mathf.Clamp(startMap-1,0,sections.Length-1);
            tape.dt=Time.fixedDeltaTime;
            if(mode==Test.ReplayThree)
            {
                if(!File.Exists(PathName)){ StopTest("Missing "+PathName); return; }
                tape=JsonUtility.FromJson<Tape>(File.ReadAllText(PathName));
                if(tape==null || tape.dt!=Time.fixedDeltaTime){StopTest("Invalid tape or fixed timestep");return;}
            }
            Spawn();
        }
        void StopTest(string reason){Debug.LogError(reason); enabled=false;}
        void Spawn()
        {
            for(int i=0;i<sections.Length;i++) sections[i].SetActive(false);
            course=sections[stage].GetComponentInChildren<CourseProgress>(true);
            float offset=course && checkpoint>0 ? course.markers[checkpoint-1] : 0;
            for(int i=0;i<2;i++) players[i].ResetAt(starts[2*stage+i].position+Vector3.right*offset);
            startX=offset;
            Speed=launchSpeed;
            if(effects) effects.ResetLook();
            sections[stage].SetActive(true);
            ready=autoRun ? .65f : 0;
            state=State.Playing;
        }
        void FixedUpdate()
        {
            var f=input.Read();
            if(autoRun) f.axis=1;
            if(state==State.Cleared)
            {
                if(mode==Test.ReplayThree ? run>=3 : !(f.reset || (autoRun && f.down))) return;
                checkpoint=stage=index=deaths=0;
                elapsed=0;
                if(mode==Test.Record) tape.frames.Clear();
                f=default;
                Spawn();
            }
            if(mode==Test.ReplayThree)
            {
                if(index>=tape.frames.Count){StopTest("Replay failed at section "+(stage+1));return;}
                f=tape.frames[index++];
            }
            else if(mode==Test.Record) tape.frames.Add(f);
            elapsed+=Time.fixedDeltaTime;
            if(state==State.Respawning)
            {
                delay-=Time.fixedDeltaTime;
                if(delay<=0) Spawn();
                return;
            }
            if(ready>0)
            {
                ready-=Time.fixedDeltaTime;
                return;
            }
            if(course && checkpoint<course.markers.Length && Travel>=course.markers[checkpoint])
            {
                checkpoint++;
                if(effects) effects.Celebrate(false);
                Debug.Log($"Map {stage+1} / checkpoint {checkpoint}");
            }
            if(f.reset){ Restart(); return; }
            if(autoRun)
            {
                float limit=Mathf.Lerp(5,maxSpeed,(Travel-startX)/38f);
                Speed=Mathf.MoveTowards(Speed,limit,acceleration*Time.fixedDeltaTime);
            }
            foreach(var p in players)
                if(state==State.Playing) p.Step(f.axis,f.down,f.up);
        }
        void Restart()
        {
            state=State.Respawning;
            delay=.24f;
            foreach(var p in players) p.Freeze(false);
        }
        public void Die(PlayerController p)
        {
            if(state!=State.Playing || p.Arrived) return;
            deaths++;
            if(effects) effects.Crash(p);
            Debug.Log($"Section {stage+1} / {p.name} / {p.transform.position}");
            Restart();
        }
        public void Finish(PlayerController p)
        {
            if(state!=State.Playing || p.Arrived) return;
            p.Freeze(true);
            if(!players[0].Arrived || !players[1].Arrived) return;
            if(effects) effects.Celebrate(true);
            if(stage+1<sections.Length){checkpoint=0; stage++; Restart(); return;}
            state=State.Cleared;
            Debug.Log("클리어!");
            if(mode==Test.Record)
            {
                File.WriteAllText(PathName,JsonUtility.ToJson(tape,true));
                Debug.Log(PathName);
            }
            if(mode==Test.ReplayThree)
            {
                Debug.Log($"Replay {++run}/3 deaths={deaths} steps={index}/{tape.frames.Count}");
                if(index!=tape.frames.Count || deaths!=0) StopTest("Replay mismatch or death");
            }
        }
        void OnGUI()
        {
            GUI.DrawTexture(new Rect(0,Screen.height/2-1,Screen.width,2),Texture2D.whiteTexture);
            string label=state==State.Cleared ? "CLEAR   ·   Restart" :
                $"DOUBLE JUMP    {stage+1}/{sections.Length}    |    R  Retry";
            if(course && state==State.Playing)
                label=$"MAP {stage+1}/{sections.Length}   {Mathf.Clamp01(Travel/course.distance):P0}   CP {checkpoint}/{course.markers.Length}   R Retry";
            if(autoRun)
            {
                if(state==State.Cleared) label="CLEAR    |    SPACE to replay";
                else if(ready>0 || state==State.Respawning) label=$"STAGE {stage+1}    /    KEY  >  OTHER GATE";
                else label=$"STAGE {stage+1}/{sections.Length}    {Mathf.Clamp01(Travel/course.distance):P0}    CP {checkpoint}/{course.markers.Length}   {Speed:F1} m/s";
            }
            GUI.Box(new Rect((Screen.width-310)/2,Screen.height/2-21,310,42),
                $"{label}\n{elapsed:F2} s    /    Deaths  {deaths}");
        }
    }
}
