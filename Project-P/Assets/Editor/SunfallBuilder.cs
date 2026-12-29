using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Rendering;
namespace Sunfall
{
public static class SunfallBuilder
{
    static string dir;
    static Material mat;
    static int serial;
    static Vector2 V(float x,float y)=>new Vector2(x,y);
    class Band
    {
        public Vector2 a,b,c,d;
        public Color color;
        public float area;
    }
    static readonly List<Band> bands=new List<Band>();
    static Color Ink(string s)
    {
        if(!ColorUtility.TryParseHtmlString("#"+s,out Color c)) throw new System.Exception(s);
        return c;
    }
    static void Q(Vector2 a,Vector2 b,Vector2 c,Vector2 d,string ink)
    {
        bands.Add(new Band{a=a,b=b,c=c,d=d,color=Ink(ink),
            area=.003f+Mathf.Abs(Vector3.Cross(c-a,d-b).z)*.5f});
    }
    static void T(float x,float y,float u,float v,float a,float b,string s)
        => Q(V(x,y),V(u,v),V(a,b),V(a,b),s);
    static void Line(float x,float y,float u,float v,float r,float end,string s)
    {
        var a=V(x,y);var b=V(u,v);var n=Vector2.Perpendicular(b-a).normalized;
        Q(a+n*r,b+n*end,b-n*end,a-n*r,s);
    }
    static void Oval(float x,float y,float rx,float ry,string s)
    {
        Vector2 P(float t)=>V(x+rx*Mathf.Cos(t),y+ry*Mathf.Sin(t));
        for(int i=0;i<10;i++){
            float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;
            Q(P(a),P(b),P(-b),P(-a),s);
        }
    }
    // Each strip receives an area-weighted share. The last strip consumes the remainder.
    static Transform Bake(Transform root,string name,int count,int order,float px=0,float py=0,float wave=0)
    {
        if(count<bands.Count || bands.Count==0) throw new System.Exception(name);
        Vector2 pivot=V(px,py);
        var verts=new Vector3[count*4];var uv=new Vector2[count*4];
        var colors=new Color32[count*4];var ids=new int[count*6];
        int used=0;
        float area=bands.Sum(k=>k.area);
        for(int j=0;j<bands.Count;j++){
            var f=bands[j];
            int left=bands.Count-j;
            int n=left==1?count-used:1+Mathf.Clamp(Mathf.RoundToInt((count-used-left)*f.area/area),0,count-used-left);
            area-=f.area;
            int rows=Mathf.Max(1,Mathf.RoundToInt(Mathf.Sqrt(n)));
            Vector2 Point(float u,float v)=>Vector2.Lerp(Vector2.Lerp(f.a,f.b,u),Vector2.Lerp(f.d,f.c,u),v)-pivot;
            for(int row=0;row<rows;row++){
                int cols=n/rows+(row<n%rows?1:0);
                for(int k=0;k<cols;k++){
                    float l=(float)k/cols,r=(k+1f)/cols,b=(float)row/rows,t=(row+1f)/rows;
                    int m=used*4,h=used*6;
                    verts[m]=Point(l,b);verts[m+1]=Point(r,b);verts[m+2]=Point(r,t);verts[m+3]=Point(l,t);
                    Color col=f.color*(.82f+.17f*t+.095f*Mathf.Sin(k*13+row*47+j));col.a=1;
                    for(int z=m;z<m+4;z++){
                        colors[z]=col;
                        float w=Mathf.Clamp01(verts[z].magnitude/3.7f);
                        uv[z]=V(w,w*3);
                    }
                    ids[h]=m;ids[h+1]=m+1;ids[h+2]=m+2;ids[h+3]=m;ids[h+4]=m+2;ids[h+5]=m+3;
                    used++;
                }
            }
        }
        bands.Clear();
        if(used!=count) throw new System.Exception("Quad budget");
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};
        mesh.vertices=verts;mesh.colors32=colors;mesh.uv=uv;mesh.triangles=ids;
        var bounds=mesh.bounds;bounds.Expand(2);mesh.bounds=bounds;
        AssetDatabase.CreateAsset(mesh,dir+"/"+(serial++)+"_"+name+".asset");
        var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(root,false);go.transform.localPosition=pivot;
        go.GetComponent<MeshFilter>().sharedMesh=mesh;
        var mr=go.GetComponent<MeshRenderer>();mr.sortingOrder=order;mr.shadowCastingMode=ShadowCastingMode.Off;
        mr.sharedMaterial=mat;
        if(wave!=0){
            var wm=new Material(mat);wm.SetFloat("_Wave",wave);
            AssetDatabase.CreateAsset(wm,dir+"/"+name+".mat");mr.sharedMaterial=wm;
        }
        return go.transform;
    }
    const string Gold="E59234",Sun="FFE297",Bronze="99421E",Black="311527",Red="B5272C";
    static void Dragon(SunfallDuel g)
    {
        var d=g.dragon=new GameObject("Aurex").transform;
        d.position=Vector3.right*4;
        Line(.4f,1.5f,2.7f,.55f,.76f,.47f,Bronze);
        Line(2.5f,.57f,4.45f,.68f,.51f,.28f,Gold);
        Line(4.3f,.6f,5.06f,1.54f,.32f,.12f,Gold);
        T(4.79f,1.34f,5.25f,1.4f,4.96f,2.32f,Sun);
        for(int i=0;i<9;i++){float x=1.6f+i*.32f;float y=.95f+Mathf.Max(0,2.6f-x)*.54f;T(x,y,x+.28f,y-.08f,x+.46f,y+.39f,Sun);}
        Bake(d,"Tail",8000,0,.5f,1.5f,.27f);
        // Burgundy membrane and gold wing fingers.
        var fan=new[]{V(4.65f,7.1f),V(3.9f,5.85f),V(4.96f,5.43f),V(4.1f,4.55f),V(5.1f,3.48f),V(3.31f,3.62f),V(3.48f,2.39f),V(1.86f,3.07f),V(1.1f,2.11f)};
        for(int i=0;i<8;i++)Q(V(-.2f,5.25f),fan[i],fan[i+1],V(-.2f,5.25f),i%2==0?"A51D28":"74192A");
        T(-.2f,5.25f,1.1f,2.11f,-.83f,2.3f,Red);
        for(int i=0;i<9;i+=2)Line(-.2f,5.25f,fan[i].x,fan[i].y,.13f,.015f,Gold);
        Line(-.75f,2.1f,-.2f,5.25f,.26f,.15f,Gold);
        Line(-.2f,5.34f,4.65f,7.1f,.07f,0,Sun);
        T(-.38f,5.1f,.05f,5.2f,-.55f,5.96f,Sun);
        g.wing=Bake(d,"Wing",20500,1,-.75f,2.1f,.19f);
        foreach(float x in new[]{-1.36f,1.22f}){
            Line(x,1.96f,x+.25f,.48f,.56f,.23f,Bronze);
            Line(x+.22f,.59f,x-.23f,.18f,.25f,.19f,Gold);
            Oval(x-.14f,.2f,.53f,.2f,Bronze);
            for(int i=0;i<3;i++){float p=x-.45f+i*.27f;T(p,.34f,p+.18f,.1f,p-.31f,0,Sun);}
        }
        Oval(.04f,1.97f,1.94f,1.14f,Bronze);
        Oval(-.25f,2.25f,1.58f,.91f,Gold);
        Oval(-1.13f,2.42f,.91f,1.26f,Gold);
        Line(-1.23f,2.38f,-1.01f,4.4f,.84f,.52f,Gold);
        Line(-1.01f,4.35f,-2.16f,4.83f,.55f,.39f,Gold);
        Line(-1.91f,4.57f,-1.33f,4.27f,.22f,.28f,Sun);
        Line(-1.33f,4.29f,-1.8f,2.14f,.25f,.19f,Sun);
        for(int i=0;i<8;i++){
            float y=2.35f+i*.27f,x=-.45f-.11f*(y-4)*(y-4);
            T(x-.3f,y,x-.19f,y+.29f,x+.36f,y+.54f,Bronze);
            Line(-1.95f+i*.058f,y,-1.47f+i*.058f,y-.14f,.031f,.008f,Bronze);
        }
        for(int j=0;j<5;j++) for(int i=0;i<10;i++){
            float x=-1.28f+i*.257f+(j%2)*.12f,y=1.58f+j*.26f-.18f*x*x;
            T(x,y,x+.29f,y+.08f,x+.19f,y-.17f,j%2==0?"C16523":"E18A2B");
            Line(x,y,x+.19f,y-.17f,.022f,.008f,Sun);
        }
        Oval(1.14f,1.74f,.64f,.75f,"C96A23");
        Line(-1.05f,2.42f,-1.4f,.45f,.41f,.19f,Gold);
        Bake(d,"Body",26500,2);
        Line(-1.65f,4.61f,-2.69f,4.15f,.49f,.55f,Bronze);
        Line(-2.55f,4.24f,-3.71f,3.62f,.51f,.19f,Gold);
        Line(-2.25f,4.15f,-3.63f,3.49f,.21f,.08f,Black);
        for(int i=0;i<7;i++){float x=-3.55f+i*.14f,y=3.63f+i*.07f;T(x,y,x+.12f,y+.05f,x+.035f,y-.15f,Sun);}
        Line(-2.17f,3.96f,-3.52f,3.25f,.16f,.08f,Bronze);
        for(int i=0;i<3;i++){
            float x=-2.89f+i*.47f;
            Line(x,4.49f,x+.78f,5.99f-i*.26f,.26f,0,Sun);
            Line(x+.13f,4.48f,x+.78f,5.99f-i*.26f,.14f,0,Gold);
        }
        T(-3.16f,4.29f,-1.6f,4.95f,-2.46f,4.12f,Gold);
        T(-3.18f,4.02f,-2.39f,4.45f,-2.74f,4.02f,Black);
        Oval(-2.83f,4.145f,.129f,.086f,"FF3710");
        Oval(-2.83f,4.15f,.039f,.078f,"FFFDA3");
        Line(-3.63f,3.73f,-2.6f,4.59f,.041f,.069f,Sun);
        Oval(-3.48f,3.71f,.065f,.045f,Black);
        g.head=Bake(d,"Crown",20000,3,-1.55f,4.62f);
        g.muzzle=new GameObject("Mouth").transform;g.muzzle.SetParent(g.head,false);
        g.muzzle.localPosition=V(-2.1f,-1.12f);
        Line(-1.53f,2.46f,-1.94f,1.08f,.33f,.18f,Gold);
        Line(-1.94f,1.08f,-2.39f,1,.2f,.14f,Bronze);
        for(int i=0;i<3;i++)T(-2.48f+i*.13f,1.1f,-2.34f+i*.13f,1,-2.76f+i*.12f,.66f,Sun);
        g.claw=Bake(d,"Talon",5000,4,-1.53f,2.46f);
    }
    static void Knight(SunfallDuel g)
    {
        var p=g.knight=new GameObject("Knight").transform;
        p.position=Vector3.left*5;
        const string steel="5780AB",ice="D4F8FF",navy="172744",aqua="32F9FF";
        T(0,1.55f,-1.34f,.48f,-.18f,.68f,"203F87");
        Line(0,1.54f,-1.64f,1.27f,.165f,.028f,aqua);
        Bake(p,"Cape",3000,10,0,1.55f,.32f);
        for(int i=0;i<2;i++){
            float x=i==0?-.18f:.18f;
            Line(x,.86f,x,.15f,.165f,.113f,i==0?navy:steel);
            Line(x-.09f,.135f,x+.26f,.092f,.135f,.091f,navy);
            Line(x-.1f,.44f,x+.11f,.48f,.042f,.045f,Gold);
            var leg=Bake(p,"Leg"+i,2000,11+i,x,.82f);
            if(i==0)g.back=leg;else g.front=leg;
        }
        Line(0,.72f,0,1.46f,.25f,.375f,steel);
        T(-.29f,1.43f,.32f,1.43f,.14f,.89f,ice);
        Line(-.3f,.86f,.3f,.86f,.074f,.074f,navy);
        Oval(0,1.72f,.327f,.352f,steel);
        T(-.23f,1.92f,.36f,1.94f,.23f,1.5f,ice);
        Line(-.05f,1.75f,.37f,1.75f,.082f,.047f,navy);
        Line(.07f,1.75f,.34f,1.75f,.027f,.012f,aqua);
        Line(-.37f,1.48f,.29f,1.45f,.09f,.055f,"108BB3");
        T(-.21f,2,.08f,2.02f,-.55f,2.29f,aqua);
        Oval(-.2f,1.37f,.24f,.209f,navy);
        Line(-.36f,1.46f,-.01f,1.41f,.056f,.032f,Gold);
        Bake(p,"Armour",8000,13);
        Line(-.14f,1.31f,.49f,1.05f,.134f,.109f,steel);
        Line(.45f,1.06f,.8f,1.06f,.068f,.062f,navy);
        Line(.73f,.79f,.73f,1.33f,.041f,.062f,Gold);
        Line(.77f,1.06f,2.19f,1.06f,.133f,0,ice);
        Line(.77f,1.01f,2.19f,1.06f,.071f,0,"23BDFF");
        g.sword=Bake(p,"Frostbrand",5000,14,-.14f,1.31f);
    }
    static Transform FX(string name,string ink,int order)
    {
        Q(V(-.5f,-.5f),V(.5f,-.5f),V(.5f,.5f),V(-.5f,.5f),ink);
        var node=Bake(null,name,1,order);
        node.gameObject.SetActive(false);return node;
    }
    [MenuItem("Tools/Sunfall/Build Dragon Duel")]
    static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        Shader shader=Shader.Find("Sunfall/Scales");
        if(!shader)throw new System.Exception("Import Scales.shader first.");
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var path=AssetDatabase.GenerateUniqueAssetPath("Assets/SunfallArena");
        dir=AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets",System.IO.Path.GetFileName(path)));
        if(string.IsNullOrEmpty(dir))throw new System.Exception("Folder error");
        bands.Clear();serial=0;
        mat=new Material(shader);AssetDatabase.CreateAsset(mat,dir+"/Gilded.mat");
        var g=new GameObject("Sunfall").AddComponent<SunfallDuel>();
        g.cam=new GameObject("Camera").AddComponent<Camera>();
        g.cam.tag="MainCamera";g.cam.orthographic=true;g.cam.orthographicSize=6;
        g.cam.transform.position=new Vector3(0,3.2f,-12);
        g.cam.clearFlags=CameraClearFlags.SolidColor;g.cam.backgroundColor=Ink("17162E");
        Oval(-4.7f,4.2f,2.24f,2.24f,"F47C51");
        Oval(-4.7f,4.2f,1.99f,1.99f,"FFBD70");
        for(int i=-12;i<=12;i++){
            float h=2.9f+Mathf.Sin(i*31f);
            T(i-3,0,i,h,i+4,0,"63334A");
        }
        for(int i=-9;i<=9;i++){
            float x=i*1.45f,h=1.64f+.8f*Mathf.Cos(i*14);
            Line(x,0,x,h,.39f,.39f,"30213D");
            T(x-.59f,h,x+.59f,h,x,h+1,"30213D");
            Line(x,h-.5f,x,h-.18f,.042f,.042f,Gold);
        }
        Line(-45,-8,45,-8,8,8,"100F22");
        Line(-22,-.069f,22,-.069f,.068f,.068f,"E47A42");
        for(int i=-12;i<=12;i++)Line(i-.48f,-.36f,i+.48f,-.36f,.18f,.18f,"37243C");
        Bake(null,"Dusk",2500,-10);
        Dragon(g);Knight(g);
        int Count(Transform t)=>t.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.vertexCount/4);
        if(Count(g.dragon)!=80000||Count(g.knight)!=20000)throw new System.Exception("Rig size");
        g.warn=FX("Danger","FF4324",6);g.fire=FX("Breath","FE6524",7);
        g.core=FX("Core","FFF49E",8);g.rock=FX("Meteor","FFB734",9);
        g.spark=FX("Impact","FFFAD1",17);
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,dir+"/Sunfall.unity"))throw new System.Exception("Scene save failed");
        Selection.activeGameObject=g.gameObject;
        Debug.Log("Sunfall | 100,000 quads | "+dir+"/Sunfall.unity");
    }
}
}
