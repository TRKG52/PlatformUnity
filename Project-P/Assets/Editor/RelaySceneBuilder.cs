using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DoubleJumpV3
{
    public static class RelaySceneBuilder
    {
        const string Menu="Tools/Double Jump V3/Create 3 Scenes";
        [MenuItem(Menu,true)]
        static bool Available()=>!EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem(Menu,false,10)]
        static void Generate()
        {
#if ENABLE_INPUT_SYSTEM
            Sprite cover=ReadSprite("cover");
            Sprite[] pages={ReadSprite("jump"),ReadSprite("relay"),ReadSprite("traps")};
            string play=LevelPairConfigEditor.GenerateGameplay();
            if(string.IsNullOrEmpty(play)) return;
            string folder=play.Substring(0,play.LastIndexOf('/'));
            string title=folder+"/01_Title.unity";
            string guide=folder+"/02_Controls.unity";
            MakeScreen(guide,pages,play,title);
            MakeScreen(title,new[]{cover},guide,null);
            // 새 씬 세 개를 앞에 두고 사용자가 등록한 씬의 순서와 활성 상태를 보존한다.
            var scenes=new List<EditorBuildSettingsScene>();
            foreach(string path in new[]{title,guide,play})
                scenes.Add(new EditorBuildSettingsScene(path,true));
            foreach(var old in EditorBuildSettings.scenes)
            {
                if(old.path==title || old.path==guide || old.path==play) continue;
                scenes.Add(old);
            }
            EditorBuildSettings.scenes=scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("Relay scenes created in "+folder+". Press Play in 01_Title.");
#else
            EditorUtility.DisplayDialog("Relay","Input System 설치 후 Active Input Handling을 New 또는 Both로 설정해 줘.","확인");
#endif
        }

        static Sprite ReadSprite(string name)
        {
            string path="Assets/RelayGuide/"+name+".png";
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer) throw new FileNotFoundException("조작법 이미지가 없습니다.",path);
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100;
            importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=2048;
            importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(!sprite) throw new IOException("Sprite import failed: "+path);
            return sprite;
        }

        static void MakeScreen(string path,Sprite[] pages,string next,string back)
        {
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=new GameObject("Main Camera").AddComponent<Camera>();
            cam.tag="MainCamera";
            cam.transform.position=Vector3.back*10;
            cam.orthographic=true;
            cam.orthographicSize=4.1f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.043f,.078f,.149f);
            cam.gameObject.AddComponent<AudioListener>();
            var art=new GameObject("Guide Artwork").AddComponent<SpriteRenderer>();
            art.sprite=pages[0];
            var screen=new GameObject(back==null?"Title":"Controls").AddComponent<RelayScreen>();
            screen.tutorial=back!=null;
            screen.pages=pages;
            screen.view=cam;
            screen.artwork=art;
            screen.nextScene=next;
            screen.backScene=back;
            if(!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
        }
    }
}
