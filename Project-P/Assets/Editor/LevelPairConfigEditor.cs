using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DoubleJumpV3
{
    [CustomEditor(typeof(LevelPairConfig))]
    public sealed class LevelPairConfigEditor : Editor
    {
        const string GenerateMenu = "Tools/Double Jump V3/Generate 5 Relay Stages";

        [MenuItem(GenerateMenu, true)]
        static bool CanGenerate() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(GenerateMenu, false, 100)]
        static void GenerateAll()
        {
#if ENABLE_INPUT_SYSTEM
            // 매번 기본 코스를 새로 생성해 기존에 수정한 에셋을 보존한다.
            var preset = ScriptableObject.CreateInstance<LevelPairConfig>();
            try
            {
                Build(preset);
            }
            finally
            {
                if (preset && !AssetDatabase.Contains(preset)) DestroyImmediate(preset);
            }
#else
            EditorUtility.DisplayDialog("Double Jump V3",
                "Input System 패키지를 설치하고 Active Input Handling을 New 또는 Both로 바꾼 뒤 에디터를 재시작해 줘.", "확인");
#endif
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
#if ENABLE_INPUT_SYSTEM
            using(new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                if(GUILayout.Button("Create Double Jump Scene"))
                    Build((LevelPairConfig)target);
#else
            EditorGUILayout.HelpBox("Input System 패키지 설치 후 Active Input Handling을 New 또는 Both로 설정해 줘.",MessageType.Error);
#endif
        }
#if ENABLE_INPUT_SYSTEM
        internal static string GenerateGameplay()
        {
            folder=null;
            var data=ScriptableObject.CreateInstance<LevelPairConfig>();
            try
            {
                Build(data,"03_Game.unity");
                if(string.IsNullOrEmpty(folder)) return null;
                var path=folder+"/03_Game.unity";
                if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) throw new IOException(path);
                return path;
            }
            finally
            {
                if(data && !AssetDatabase.Contains(data)) DestroyImmediate(data);
            }
        }

        static Sprite tile,triangle;
        static PhysicsMaterial2D smooth;
        static string folder;
        static readonly Color green=new Color(.19f,.74f,.52f);
        static readonly Color red=new Color(1,.19f,.26f);

        static void Build(LevelPairConfig data,string sceneFile="DoubleJumpV3.unity")
        {
            if(data.upper.Length==0 || data.upper.Length!=data.lower.Length)
            {
                Debug.LogError("Upper와 Lower의 길이를 동일하게 설정해 줘."); return;
            }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            // 기존 태그, 씬, 에셋은 덮어쓰지 않는다.
            if(System.Array.IndexOf(UnityEditorInternal.InternalEditorUtility.tags,"Ground")<0)
            {
                var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
                var list=tags.FindProperty("tags");
                int n=list.arraySize;
                list.InsertArrayElementAtIndex(n);
                list.GetArrayElementAtIndex(n).stringValue="Ground";
                tags.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
            folder=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets","DoubleJumpGenerated"));
            if(string.IsNullOrEmpty(folder)) throw new IOException("생성 폴더를 만들 수 없어.");
            if(!AssetDatabase.Contains(data))
                AssetDatabase.CreateAsset(data,folder+"/LevelPair.asset");
            tile=MakeSprite("Tile",false);
            triangle=MakeSprite("Spike",true);
            smooth=new PhysicsMaterial2D("ZeroFriction"){friction=0,bounciness=0};
            AssetDatabase.CreateAsset(smooth,folder+"/ZeroFriction.physicsMaterial2D");
            var actions=ScriptableObject.CreateInstance<InputActionAsset>();
            var map=actions.AddActionMap("Player");
            bool runnerMode=data.upper.Length==5 && !string.IsNullOrEmpty(data.upper[0].route);
            if(!runnerMode) map.AddAction("Move",InputActionType.Value).AddCompositeBinding("1DAxis")
                .With("Negative","<Keyboard>/a").With("Positive","<Keyboard>/d");
            map.AddAction("Jump",InputActionType.Button,"<Keyboard>/space");
            map.AddAction("Restart",InputActionType.Button,"<Keyboard>/r");
            string path=folder+"/PlayerInputActions.inputactions";
            File.WriteAllText(path,actions.ToJson());
            DestroyImmediate(actions);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if(!asset) throw new System.InvalidOperationException("Input Actions import failed");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root=new GameObject("Double Jump V3");
            var game=root.AddComponent<DualGameManager>();
            game.autoRun=runnerMode;
            if(runnerMode) game.effects=root.AddComponent<RunnerEffects>();
            game.input=root.AddComponent<SharedInputController>();
            game.input.actions=asset;
            game.players=new PlayerController[2];
            game.sections=new GameObject[data.upper.Length];
            game.starts=new Transform[2*game.sections.Length];
            for(int i=0;i<game.sections.Length;i++)
                game.sections[i]=Node(root.transform,"Section "+(i+1),i*512,0);
            for(int side=0;side<2;side++)
            {
                bool top=side==0;
                string label=top?"Upper":"Lower";
                var obj=Shape(root.transform,label+"Player",0,.52f-side*40,1,1,
                    top?new Color(.2f,.66f,1):new Color(1,.51f,.12f));
                obj.tag="Player";
                obj.AddComponent<BoxCollider2D>().sharedMaterial=smooth;
                var rb=obj.AddComponent<Rigidbody2D>();
                rb.gravityScale=2.5f;
                rb.freezeRotation=true;
                rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                rb.sleepMode=RigidbodySleepMode2D.NeverSleep;
                var p=obj.AddComponent<PlayerController>();
                game.players[side]=p;
                p.game=game;
                var cam=Node(root.transform,label+"Camera",3,1-40*side).AddComponent<Camera>();
                cam.transform.position+=Vector3.back*10;
                cam.orthographic=true;
                cam.orthographicSize=3.2f;
                cam.rect=new Rect(0,top ? .5f : 0,1,.5f);
                cam.clearFlags=CameraClearFlags.SolidColor;
                cam.backgroundColor=top?new Color(.055f,.1f,.19f):new Color(.14f,.09f,.15f);
                cam.gameObject.AddComponent<CameraFollow>().target=obj.transform;
                if(top){ cam.gameObject.AddComponent<AudioListener>(); cam.tag="MainCamera"; }
                for(int i=0;i<game.sections.Length;i++)
                {
                    var world=Node(game.sections[i].transform,label+"World",0,-40*side).transform;
                    var course=top?data.upper[i]:data.lower[i];
                    game.starts[i*2+side]=Node(world,"Start",course.start,.52f).transform;
                    Course(world,course,p,data);
                }
                obj.transform.position=game.starts[side].position;
            }
            if(runnerMode)
                for(int i=0;i<game.sections.Length;i++)
                    AddRelays(game,i,data.upper[i]);
            for(int i=1;i<game.sections.Length;i++) game.sections[i].SetActive(false);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,folder+"/"+sceneFile))
                Debug.LogError("씬 저장 실패");
            else Debug.Log($"Double Jump V3 | {game.sections.Length} levels | {scene.path}",root);
            Selection.activeGameObject=root;
        }

        static Sprite MakeSprite(string label,bool spike)
        {
            var tex=new Texture2D(64,64);
            for(int y=0;y<64;y++)
                for(int x=0;x<64;x++)
                    tex.SetPixel(x,y,spike && Mathf.Abs(x-31.5f)>(64-y)*.5f?Color.clear:Color.white);
            tex.Apply();
            string path=folder+"/"+label+".png";
            File.WriteAllBytes(path,tex.EncodeToPNG());
            DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=64;
            importer.alphaIsTransparency=true;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static GameObject Node(Transform parent,string label,float x,float y)
        {
            var go=new GameObject(label);
            go.transform.SetParent(parent,false);
            go.transform.localPosition=new Vector3(x,y,0);
            return go;
        }
        static GameObject Shape(Transform parent,string label,float x,float y,float w,float h,Color color,bool spike=false)
        {
            var go=Node(parent,label,x,y);
            go.transform.localScale=new Vector3(w,h,1);
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sprite=spike?triangle:tile;
            sr.color=color;
            return go;
        }
        static GameObject Ground(Transform parent,float a,float b,bool fragile=false)
        {
            var go=Shape(parent,fragile?"Crumbling":"Ground",(a+b)/2,-.35f,b-a,.7f,
                fragile?new Color(1,.57f,.17f):green);
            go.tag="Ground";
            go.AddComponent<BoxCollider2D>().sharedMaterial=smooth;
            return go;
        }
        static GameObject Spikes(Transform parent,float x,float width,float height,bool ceiling=false)
        {
            var row=Node(parent,ceiling?"Ceiling":"Spikes",x,ceiling?height+.5f:0);
            int n=Mathf.Max(1,Mathf.RoundToInt(width/.5f));
            float w=width/n;
            for(int i=0;i<n;i++)
            {
                var go=Shape(row.transform,"Tooth",(i+.5f)*w,ceiling?-.25f:height/2,w,ceiling ? .5f : height,red,true);
                if(ceiling) go.transform.localRotation=Quaternion.Euler(0,0,180);
                var poly=go.AddComponent<PolygonCollider2D>();
                poly.pathCount=1;
                poly.SetPath(0,new[]{new Vector2(-.5f,-.5f),new Vector2(0,.5f),new Vector2(.5f,-.5f)});
                poly.isTrigger=true;
                go.AddComponent<Hazard>();
            }
            return row;
        }
        static void AddRelays(DualGameManager game,int stage,LevelPairConfig.Course route)
        {
            int number=0;
            LevelPairConfig.Visit(route,(key,x)=>
            {
                if(key!='R') return;
                int side=(stage+number)%2;
                int height=(stage+2+number)%3;
                number++;
                Transform source=game.starts[2*stage+side].parent;
                Transform other=game.starts[2*stage+1-side].parent;
                float y=height==2 ? 2.38f : height==1 ? 1.29f : .52f;
                Color link=side==0 ? new Color(.22f,.95f,1) : new Color(1,.69f,.18f);
                var gem=Shape(source,"Relay Key",x,y,.55f,.55f,link);
                gem.transform.localRotation=Quaternion.Euler(0,0,45);
                gem.GetComponent<SpriteRenderer>().sortingOrder=4;
                Shape(gem.transform,"Core",0,0,.48f,.48f,Color.white).GetComponent<SpriteRenderer>().sortingOrder=5;
                var gate=Shape(other,"Relay Lock",x+2.6f,1.75f,.32f,3.5f,link);
                gate.AddComponent<BoxCollider2D>().isTrigger=true;
                gate.AddComponent<Hazard>();
                for(int j=0;j<3;j++)
                    Shape(gate.transform,"Band",0,(j-1)*.28f,1.6f,.034f,Color.white).GetComponent<SpriteRenderer>().sortingOrder=2;
                var relay=Node(source,"Relay "+number,x,y).AddComponent<RelayLock>();
                relay.source=game.players[side];
                relay.key=gem;
                relay.gate=gate;
                relay.tint=link;
            },null);
        }

        static void LongCourse(Transform world,LevelPairConfig.Course c,PlayerController player,LevelPairConfig data)
        {
            bool low=c.bottom;
            float edge=-5;
            float difficulty=Mathf.Clamp01(.82f+(c.rank-1)*.045f);
            float width=.95f+.85f*difficulty;
            var saves=new System.Collections.Generic.List<float>();
            LevelPairConfig.Visit(c,(key,x)=>
            {
                switch(key)
                {
                    case 'A': case 'B': case 'D':
                        if(key=='D' || (key=='B')==low) Spikes(world,x,width,.32f+.13f*difficulty);
                        break;
                    case 's': case 't':
                        if((key=='t')==low) Spikes(world,x,.38f+.18f*difficulty,.18f);
                        else Spikes(world,x-1.15f,3,2.21f-.025f*c.rank,true);
                        break;
                    case 'p': case 'q':
                        if((key=='q')==low)
                        {
                            var trap=Node(world,"Ambush",x-2,0).AddComponent<TriggeredSpike>();
                            trap.player=player.transform;
                            trap.config=data;
                            trap.teeth=Spikes(world,x,width,.42f);
                            trap.warningMark=Shape(world,"Warning",x+width/2,.04f,width,.08f,Color.yellow);
                            trap.teeth.SetActive(false);
                            trap.warningMark.SetActive(false);
                        }
                        else Spikes(world,x+.3f,.85f,.3f);
                        break;
                    case 'U': case 'V': case 'W':
                        if(key=='W' || (key=='V')==low)
                        {
                            Ground(world,edge,x);
                            float gap=1.65f+.55f*difficulty;
                            float start=x+gap;
                            var block=Ground(world,start,start+2,true).AddComponent<CrumblingPlatform>();
                            block.delay=Mathf.Max(.45f,data.collapse-.2f*difficulty);
                            edge=start+2+gap;
                        }
                        break;
                    case 'g': case 'h':
                        // 아래 빔은 뛰어넘고, 머리 위 빔에서는 점프를 참는다.
                        if((key=='h')==low)
                        {
                            bool high=key=='h';
                            var beam=Shape(world,high?"Stay low":"Jump beam",x+.4f,
                                high?1.37f:.44f,high?2.3f:1.15f,.2f,red);
                            beam.AddComponent<BoxCollider2D>().isTrigger=true;
                            beam.AddComponent<Hazard>();
                            for(int i=-1;i<=1;i+=2)
                                Shape(world,"Emitter",x+.4f+i*(high?1.15f:.575f),
                                    high?1.37f:.44f,.14f,.32f,Color.yellow);
                        }
                        break;
                    case 'j':
                        // 두 번의 짧은 점프. 두 번째는 반대 화면이 높이를 제한한다.
                        float second=2.95f-.07f*c.rank;
                        Spikes(world,low?x+second:x,.4f,.16f);
                        Spikes(world,(low?x:x+second)-.85f,2.2f,2.17f,true);
                        break;
                    case 'm':
                        for(int n=0;n<3;n++)
                            if((n==1)==low) Spikes(world,x+n*(4.5f-.09f*c.rank),1.08f,.37f);
                        break;
                    case 'x': case 'b':
                        bool drop=key=='b';
                        if(low==drop)
                        {
                            var marker=Shape(world,"Impact zone",x+.53f,.035f,1.06f,.07f,Color.yellow);
                            var hit=Shape(world,drop?"Drop press":"Sliding blade",x+.53f,.43f,
                                drop?1.06f:.72f,drop ? .86f:.72f,red);
                            hit.AddComponent<BoxCollider2D>().isTrigger=true;
                            hit.AddComponent<Hazard>();
                            var trap=hit.AddComponent<RunnerTrap>();
                            trap.runner=player.transform;
                            trap.marker=marker;
                            trap.drop=drop;
                        }
                        break;
                    case 'c': case 'd':
                        // 첫 긴 점프 착지 직후 반대 화면에 두 번째 가시가 나타난다.
                        Spikes(world,x+(((key=='d')==low) ? 0 : 4.45f-.1f*c.rank),1.18f,.36f);
                        break;
                }
            },x=>
            {
                saves.Add(x);
                Shape(world,"Checkpoint",x,1,.09f,2,Color.cyan);
                Shape(world,"Checkpoint light",x,2,.42f,.42f,Color.cyan).transform.localRotation=Quaternion.Euler(0,0,45);
            });
            Ground(world,edge,c.goal+4);
            if(!low)
            {
                var info=world.gameObject.AddComponent<CourseProgress>();
                info.markers=saves.ToArray();
                info.distance=c.goal;
            }
        }

        static void Course(Transform world,LevelPairConfig.Course c,PlayerController p,LevelPairConfig data)
        {
            if(!string.IsNullOrEmpty(c.route)) LongCourse(world,c,p,data);
            else if(c.bridge)
            {
                Ground(world,-5,c.bridgeX-1.7f);
                Ground(world,c.bridgeX,c.bridgeX+2,true).AddComponent<CrumblingPlatform>().delay=data.collapse;
                Ground(world,c.bridgeX+3.7f,c.goal+4);
            }
            else Ground(world,-5,c.goal+4);
            foreach(var s in c.spikes) Spikes(world,s.x,s.y,c.height);
            if(c.ceiling) Spikes(world,c.ceilingX,c.ceilingWidth,c.ceilingTip,true);
            if(c.popup)
            {
                var trap=Node(world,"Trigger",c.triggerX,0).AddComponent<TriggeredSpike>();
                trap.player=p.transform;
                trap.config=data;
                trap.teeth=Spikes(world,c.popupX,1,.35f);
                trap.warningMark=Shape(world,"Warning",c.popupX+.5f,.04f,1,.08f,Color.yellow);
                trap.teeth.SetActive(false);
                trap.warningMark.SetActive(false);
            }
            var flag=Node(world,"Flag",c.goal,0);
            Shape(flag.transform,"Pole",0,1,.07f,2,Color.white);
            Shape(flag.transform,"Banner",.39f,1.7f,.8f,.55f,new Color(1,.83f,.14f));
            var box=flag.AddComponent<BoxCollider2D>();
            box.isTrigger=true;
            box.size=new Vector2(.5f,3.4f);
            box.offset=new Vector2(0,1.7f);
            flag.AddComponent<GoalFlag>().owner=p;
        }
#endif
    }
}
