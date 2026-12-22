using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DoubleJumpV3
{
    // 타이틀과 조작법은 별도 씬이며 설명 그림은 같은 씬 안에서 교체한다.
    public sealed class RelayScreen : MonoBehaviour
    {
        public Camera view;
        public SpriteRenderer artwork;
        public Sprite[] pages;
        public string nextScene, backScene;
        public bool tutorial;
        int page;
        bool loading;
        float opened;
        string error;
        static readonly string[] Labels={"JUMP","RELAY","TRAPS"};

        void Start()
        {
            opened=Time.unscaledTime;
            Show(0);
        }

        void Show(int number)
        {
            if(pages==null || pages.Length==0 || !artwork || !view)
            {
                error="Missing artwork or camera";
                return;
            }
            page=(number+pages.Length)%pages.Length;
            artwork.sprite=pages[page];
            Fit();
        }

        void Fit()
        {
            if(!artwork || !artwork.sprite || !view) return;
            var size=artwork.sprite.bounds.size;
            view.orthographicSize=.5f*Mathf.Max(size.x/(.94f*view.aspect),size.y/.69f);
            artwork.transform.position=Vector3.up*(view.orthographicSize*.045f);
        }

        void Go(string path)
        {
            if(loading || string.IsNullOrEmpty(path) || Time.unscaledTime-opened<.2f) return;
            int index=SceneUtility.GetBuildIndexByScenePath(path);
            if(index<0 || !Application.CanStreamedLevelBeLoaded(index))
            {
                error="Check Build Profiles > Scene List";
                Debug.LogError(error+" / "+path);
                return;
            }
            loading=true;
            SceneManager.LoadSceneAsync(index,LoadSceneMode.Single);
        }

        void Update()
        {
            Fit();
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            if(loading || keyboard==null || Time.unscaledTime-opened<.2f) return;
            if(keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                Go(nextScene);
            else if(tutorial)
            {
                if(keyboard.escapeKey.wasPressedThisFrame) Go(backScene);
                else if(keyboard.leftArrowKey.wasPressedThisFrame) Show(page-1);
                else if(keyboard.rightArrowKey.wasPressedThisFrame) Show(page+1);
            }
#endif
        }

        static void Panel(Rect area, Color color)
        {
            var old=GUI.color;
            GUI.color=color;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }
        static bool Button(Rect area,string label,GUIStyle font,bool main=false)
        {
            bool hover=area.Contains(Event.current.mousePosition);
            Color tint=main ? new Color(.26f,.95f,1f) : new Color(.13f,.22f,.34f);
            Panel(area,hover?Color.Lerp(tint,Color.white,.22f):tint);
            font.normal.textColor=main ? new Color(.04f,.08f,.15f) : Color.white;
            GUI.Label(area,label,font);
            return GUI.Button(area,GUIContent.none,GUIStyle.none);
        }
        void OnGUI()
        {
            float w=Screen.width,h=Screen.height;
            float u=Mathf.Min(w/1120f,h/620f);
            var font=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,
                fontStyle=FontStyle.Bold,fontSize=Mathf.Max(10,Mathf.RoundToInt(22*u))};
            font.normal.textColor=Color.white;
            string heading=tutorial ? "HOW TO PLAY     /     "+(page+1)+" OF "+pages.Length+
                "     /     "+(page<Labels.Length?Labels[page]:"GUIDE") : "DOUBLE JUMP     /     RELAY";
            GUI.Label(new Rect(0,0,w,h*.12f),heading,font);
            if(!string.IsNullOrEmpty(error)) GUI.Label(new Rect(0,h*.83f,w,h*.06f),error,font);
            float y=h*.92f-26*u,mid=w*.5f;
            if(tutorial)
            {
                if(Button(new Rect(mid-506*u,y,165*u,52*u),"ESC   TITLE",font)) Go(backScene);
                if(Button(new Rect(mid-319*u,y,128*u,52*u),"<  PREV",font)) Show(page-1);
                if(Button(new Rect(mid-169*u,y,128*u,52*u),"NEXT  >",font)) Show(page+1);
            }
            var action=new Rect(tutorial?mid-19*u:mid-221*u,y,442*u,52*u);
            string text=loading ? "LOADING..." : tutorial ? "SPACE     START RUN" : "SPACE     HOW TO PLAY";
            if(Button(action,text,font,true)) Go(nextScene);
        }
    }
}
