using UnityEngine;

namespace DoubleJumpV3
{
    [CreateAssetMenu(menuName="Double Jump V3/Level Pair", fileName="LevelPair")]
    public sealed class LevelPairConfig : ScriptableObject
    {
        [System.Serializable]
        public class Course
        {
            public float start, goal = 12;
            [HideInInspector] public string route;
            [HideInInspector] public int rank;
            [HideInInspector] public bool bottom;
            public Vector2[] spikes = new Vector2[0]; // x, 폭
            public bool ceiling, popup, bridge;
            public float ceilingX=3, ceilingWidth=3, ceilingTip=2.1f;
            public float popupX=4, triggerX=2, bridgeX=14;
            public float height=.35f;
        }
        // 공백은 공동 체크포인트, 각 문자는 상하 한 쌍의 장애물이다.
        static readonly string[] Routes = {
            "cWgstdVh sUdhWtcg hVcsWpdt gWdtUshc",
            "xpWsjgdt VhqctxUs djsWgxpt xctVjhWq",
            "bWjtxdgU cgVbsjhp tWbxjcds hqjbWxtd",
            "mshWxbjd tVmgbxjs Wdjmhtbx gmbUjxtc",
            "jmWxbths dcxVjmbg bjmWstxd xgUmbjch tWmxjbds",
        };
        public Course[] upper = Presets(false);
        public Course[] lower = Presets(true);

        static Course[] Presets(bool bottom)
        {
            var result=new Course[Routes.Length];
            for(int i=0;i<result.Length;i++)
            {
                var c=new Course {route=Routes[i],rank=i+1,bottom=bottom};
                c.goal=Visit(c,null,null);
                result[i]=c;
            }
            return result;
        }

        public static float Visit(Course c,System.Action<char,float> obstacle,System.Action<float> checkpoint)
        {
            float x=0;
            foreach(string group in c.route.Split(' '))
            {
                if(x>0) checkpoint?.Invoke(x);
                x+=4;
                obstacle?.Invoke('R',x);
                x+=7;
                foreach(char key in group)
                {
                    obstacle?.Invoke(key,x);
                    x+="UVW".Contains(key.ToString()) ? 10 : "cd".Contains(key.ToString()) ? 9 : key=='m' ? 13 : key=='j' ? 6 : 6.4f-.2f*c.rank;
                }
                x+=2;
            }
            return x;
        }
        [Min(0)] public float warning=.25f, collapse=.7f;
        [Min(.05f)] public float active=1, idle=1;
    }
}
