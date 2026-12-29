using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Ember500
{
    public static class EmberBuilder
    {
        static string folder;
        static Mesh quad;
        static Shader shader;
        static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();

        [MenuItem("Tools/Ember 500/Build Arena")]
        static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Stop Play Mode before building.");
                return;
            }
            if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            shader = Shader.Find(GraphicsSettings.currentRenderPipeline == null ?
                "Unlit/Color" : "Universal Render Pipeline/Unlit");
            if(!shader) throw new InvalidOperationException("Use Built-in or URP.");
            folder = AssetDatabase.GenerateUniqueAssetPath("Assets/Ember500Generated");
            string guid = AssetDatabase.CreateFolder("Assets",System.IO.Path.GetFileName(folder));
            folder = AssetDatabase.GUIDToAssetPath(guid);
            if(string.IsNullOrEmpty(folder)) throw new InvalidOperationException("Folder creation failed.");
            palette.Clear();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var source = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad = source.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(source);
            var arena = new GameObject("Ember Duel").AddComponent<EmberArena>();
            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.orthographic=true;
            cam.orthographicSize=4.65f;
            cam.transform.position=new Vector3(0,1.45f,-10);
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=ColorOf("151932");
            arena.view=cam;
            Stage();
            arena.player=Character(false);
            arena.enemy=Character(true);
            AssetDatabase.SaveAssets();
            if(!EditorSceneManager.SaveScene(scene,folder+"/Duel.unity"))
                throw new InvalidOperationException("Scene save failed.");
            Selection.activeObject=arena.gameObject;
            Debug.Log("Ember 500 | Two rigs verified. Press Play. "+folder);
        }

        static Color ColorOf(string hex)
        {
            if(!ColorUtility.TryParseHtmlString("#"+hex,out Color color))
                throw new ArgumentException(hex);
            return color;
        }

        static Transform Square(Transform parent,string title,string hex)
        {
            if(!palette.TryGetValue(hex,out Material mat))
            {
                mat=new Material(shader);
                mat.color=ColorOf(hex);
                AssetDatabase.CreateAsset(mat,folder+"/Ink_"+hex+".mat");
                palette.Add(hex,mat);
            }
            var go=new GameObject(title,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=quad;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            go.transform.localScale=new Vector3(1.055f,1.055f,1);
            return go.transform;
        }

        // Fail during generation if a shape ignores its weight in any sampled state.
        static void VerifyWeights(EmberRig rig,int facing)
        {
            var baseline=new Quaternion[rig.tiles.Length];
            foreach(Motion motion in Enum.GetValues(typeof(Motion)))
            {
                float age=motion==Motion.Hit ? .08f : .32f;
                rig.influence=0;
                rig.Pose(motion,age,.42f,facing);
                for(int i=0;i<baseline.Length;i++)
                    baseline[i]=rig.tiles[i].node.localRotation;
                rig.influence=1;
                rig.Pose(motion,age,.42f,facing);
                for(int i=0;i<baseline.Length;i++)
                {
                    var tile=rig.tiles[i];
                    Quaternion q=tile.node.localRotation;
                    if(tile.weight<=0 || tile.weight>1 ||
                       (Mathf.Abs(q.z-baseline[i].z)+Mathf.Abs(q.w-baseline[i].w)<.000001f))
                        throw new InvalidOperationException($"Weight check failed: {motion} on {tile.node.name}");
                }
            }
        }

        static DuelActor Character(bool evil)
        {
            string title=evil?"Wraith":"Knight";
            var root=new GameObject(title);
            var actor=root.AddComponent<DuelActor>();
            actor.monster=evil;
            if(evil) { actor.speed=1.65f; actor.damage=16; actor.reach=2.32f; }
            var rig=new GameObject("Weighted Quads").AddComponent<EmberRig>();
            rig.transform.SetParent(root.transform,false);
            actor.rig=rig;
            var tiles=new List<EmberRig.Tile>(500);
            void Grid(Part part,int width,int height,float left,float bottom)
            {
                var group=new GameObject(part.ToString()).transform;
                group.SetParent(rig.transform,false);
                for(int y=0;y<height;y++)
                for(int x=0;x<width;x++)
                {
                    string ink=Paint(part,x,y,width,height,evil);
                    Transform tile=Square(group,$"{part}_{x}_{y}",ink);
                    float w=(y+.5f)/height;
                    if(part==Part.Scarf) w=1-(x+.5f)/width;
                    if(part==Part.FrontLeg || part==Part.RearLeg ||
                       part==Part.FrontArm || part==Part.RearArm) w=1-w;
                    // Reuse top helmet tiles for the monster's two horns.
                    Vector2 delta=Vector2.zero;
                    if(evil && part==Part.Helm && y>=7 && (x<3 || x>8)){
                        int row=y-7;
                        float side=x<=5?-1:1;
                        float column=x<=5?x:11-x;
                        delta=new Vector2(side*(5.5f+row*.4f-column*(1-row*.22f))-(left+x+.5f),0);
                    }
                    tiles.Add(new EmberRig.Tile { node=tile,part=part,
                        offset=new Vector2(left+x+.5f,bottom+y+.5f)+delta,weight=w });
                }
            }
            Grid(Part.RearLeg,5,10,-2.5f,-10);
            Grid(Part.FrontLeg,5,10,-2.5f,-10);
            Grid(Part.RearArm,4,10,-2,-10);
            Grid(Part.Body,10,10,-5,0);
            Grid(Part.Helm,12,10,-6,-5);
            Grid(Part.Scarf,10,4,-10,-2);
            Grid(Part.Blade,3,20,-1.5f,-2);
            Grid(Part.FrontArm,4,10,-2,-10);
            rig.tiles=tiles.ToArray();
            if(tiles.Count!=500 || rig.GetComponentsInChildren<MeshRenderer>().Length!=500)
                throw new InvalidOperationException("Expected 500 quads per rig.");
            VerifyWeights(rig,evil?-1:1);
            rig.Pose(Motion.Idle,0,0,evil?-1:1);
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,folder+"/"+title+".prefab");
            if(!prefab) throw new InvalidOperationException("Failed to save "+title);
            Object.DestroyImmediate(root);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position=Vector3.right*(evil?3:-3);
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            return instance.GetComponent<DuelActor>();
        }

        static string Paint(Part part,int x,int y,int width,int height,bool evil)
        {
            const string dark="121528", shadow="303451", gold="FFBC55";
            string light=evil?"B789CE":"E4FAFF", mid=evil?"674781":"80AAC9";
            string glow=evil?"FF613C":"37F9EF", cloth=evil?"98225B":"DE4932";
            bool rim=x==0 || x==width-1 || y==0 || y==height-1;
            switch(part)
            {
                case Part.Blade:
                    if(y<3) return dark;
                    if(y==3) return gold;
                    return x==0?mid:x==1?light:glow;
                case Part.Scarf: return y==3?gold:y==0?dark:cloth;
                case Part.Helm:
                    if(y==1) return cloth;
                    if(y>=4 && y<=6 && x>=4) return y==5 && x>=7?glow:dark;
                    if(rim) return dark;
                    if(y==8 || x==9) return light;
                    if(x==3 && y==4) return gold;
                    return x<3 || y<3?shadow:mid;
                case Part.Body:
                    if(y==2) return x==5?gold:dark;
                    if(y==9) return cloth;
                    if(Math.Abs(x-6)+Math.Abs(y-6)<3) return glow;
                    return rim?dark:x>6?light:mid;
                case Part.RearArm:
                case Part.RearLeg: return rim?dark:shadow;
                default:
                    if(y==3 || y==8) return gold;
                    return rim?dark:y<3?shadow:x==1?mid:light;
            }
        }

        static void Stage()
        {
            var bg=new GameObject("Moon Keep").transform;
            void Block(float x,float y,float z,float width,float height,string color)
            {
                var node=Square(bg,"Stone",color);
                node.localPosition=new Vector3(x,y,z);
                node.localScale=new Vector3(width,height,1);
            }
            for(int i=-9;i<=9;i++)
            {
                float w=Mathf.Sqrt(95-i*i)*.28f;
                Block(0,3.55f+i*.14f,6,w,.141f,"FFAA71");
            }
            for(int i=-18;i<=18;i++)
            {
                float h=1.3f+Mathf.Cos(i*4.5f)*.65f;
                Block(i*.68f,h*.5f,5,.7f,h,"373355");
            }
            foreach(int side in new[]{-1,1})
            for(int i=0;i<3;i++)
            {
                float x=side*(5+i*2.4f);
                Block(x,3,3,.84f,7,"22233F");
                Block(x,3.8f,2.9f,1.15f,.32f,"454064");
                Block(x,2.4f,2.8f,.19f,1.8f,"9E4459");
            }
            Block(0,-10,1,100,20,"101327");
            Block(0,-.075f,.9f,100,.15f,"857199");
            for(int i=-11;i<=11;i++) Block(i*1.2f,-.32f,.8f,1.15f,.31f,"2B2946");
        }
    }
}
