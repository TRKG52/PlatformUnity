using UnityEngine;
using UnityEngine.InputSystem;

namespace Ember500
{
    public sealed class EmberArena : MonoBehaviour
    {
        public DuelActor player, enemy;
        public Camera view;
        InputAction move, attack, reset, weights;
        float previousInfluence=1f;
        float buffer;

        void Awake()
        {
            move = new InputAction("Move",InputActionType.Value);
            move.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/a").With("Positive","<Keyboard>/d");
            move.AddCompositeBinding("1DAxis").With("Negative","<Keyboard>/leftArrow").With("Positive","<Keyboard>/rightArrow");
            attack = new InputAction("Attack",InputActionType.Button,"<Mouse>/leftButton");
            attack.AddBinding("<Keyboard>/j");
            weights = new InputAction("Weights",InputActionType.Button,"<Keyboard>/w");
            reset = new InputAction("Reset",InputActionType.Button,"<Keyboard>/r");
            Restart();
        }
        void OnEnable() { move.Enable(); attack.Enable(); reset.Enable(); weights.Enable(); }
        void OnDisable() { move.Disable(); attack.Disable(); reset.Disable(); weights.Disable(); }
        void OnDestroy() { move?.Dispose(); attack?.Dispose(); reset?.Dispose(); weights?.Dispose(); }

        void Restart()
        {
            buffer = 0;
            player.ResetActor(-3,1);
            enemy.ResetActor(3,-1);
        }
        void Update()
        {
            if (reset.WasPressedThisFrame()) Restart();
            if (weights.WasPressedThisFrame())
            {
                if(player.rig.influence>0){
                    previousInfluence=player.rig.influence;
                    player.rig.influence=0;
                } else player.rig.influence=previousInfluence;
            }
            view.orthographicSize = Mathf.Max(3.7f,8.2f/view.aspect);
            float dt = Time.deltaTime;
            if (attack.WasPressedThisFrame()) buffer = .13f;
            if (!player.Dead && !enemy.Dead)
            {
                Motion old = player.State;
                player.Tick(enemy,move.ReadValue<float>(),buffer>0,dt);
                if (old!=Motion.Attack && player.State==Motion.Attack) buffer=0;
                if (!enemy.Dead) enemy.Tick(player,0,false,dt);
            }
            else
            {
                player.Tick(enemy,0,false,dt);
                enemy.Tick(player,0,false,dt);
            }
            buffer-=dt;
            player.DrawPose();
            enemy.DrawPose();
        }

        static void Bar(DuelActor actor,float x,string title, Color tint)
        {
            float width = Screen.width*.36f;
            GUI.color = new Color(.09f,.10f,.18f);
            GUI.DrawTexture(new Rect(x,42,width,9),Texture2D.whiteTexture);
            GUI.color = tint;
            GUI.DrawTexture(new Rect(x,42,width*actor.HP/actor.maxHP,9),Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(x,15,width,24),$"{title}    {actor.HP} / {actor.maxHP}    {actor.State}");
        }
        void OnGUI()
        {
            Bar(player,Screen.width*.05f,"KNIGHT",Color.cyan);
            Bar(enemy,Screen.width*.59f,"WRAITH",new Color(1,.36f,.24f));
            var style = new GUIStyle(GUI.skin.label) { alignment=TextAnchor.MiddleCenter };
            GUI.Label(new Rect(0,Screen.height-48,Screen.width,32),"A / D   MOVE       J / LMB   SLASH       R   RESTART       W   WEIGHTS " + (player.rig.influence>0?"ON":"OFF"),style);
            if (player.Dead || enemy.Dead)
            {
                style.fontSize=24;
                GUI.Label(new Rect(0,64,Screen.width,50),player.Dead?"DEFEAT    /    R":"VICTORY    /    R",style);
            }
        }
    }
}
