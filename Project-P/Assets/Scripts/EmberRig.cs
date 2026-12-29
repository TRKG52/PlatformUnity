using UnityEngine;

namespace Ember500
{
    public enum Motion { Idle, Walk, Attack, Hit, Death }
    public enum Part { RearLeg, FrontLeg, RearArm, Body, Helm, Scarf, Blade, FrontArm }

    public sealed class EmberRig : MonoBehaviour
    {
        [System.Serializable]
        public struct Tile
        {
            public Transform node;
            public Part part;
            public Vector2 offset;
            [Range(0,1)] public float weight;
        }
        public Tile[] tiles;
        [Range(0,1)] public float influence = 1;

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c*v.x-s*v.y, s*v.x+c*v.y);
        }

        public void Pose(Motion state, float age, float clock, int facing)
        {
            // Freeze secondary motion after the fall.
            if (state == Motion.Death) clock -= Mathf.Max(0,age-.58f);
            float phase = clock * 11;
            float step = state == Motion.Walk ? Mathf.Sin(phase) : 0;
            float breath = Mathf.Sin(clock*3);
            float t = Mathf.Clamp01(age / DuelActor.AttackTime);
            float wind = 0, cut = 0;
            if (state == Motion.Attack)
            {
                wind = Mathf.SmoothStep(0,1,t/.30f)*(1-Mathf.SmoothStep(0,1,(t-.30f)/.18f));
                cut = Mathf.SmoothStep(0,1,(t-.30f)/.20f)*(1-Mathf.SmoothStep(0,1,(t-.59f)/.41f));
            }
            float hurt = state == Motion.Hit ? 1-Mathf.Clamp01(age/.24f) : 0;
            float fall = state == Motion.Death ? Mathf.SmoothStep(0,1,age/.58f) : 0;
            // Distal pieces lag behind the main joint. Values are in tile units.
            float flex = state switch
            {
                Motion.Walk => .52f*step,
                Motion.Attack => .82f*(wind-cut),
                Motion.Hit => -1.15f*hurt,
                Motion.Death => -.9f*fall,
                _ => .24f*breath
            };
            float lean = 12*wind-14*cut+19*hurt;
            Vector2 hip = new Vector2(2*cut-hurt,10+.35f*breath-.65f*Mathf.Abs(step)-cut);
            Vector2 shoulder = new Vector2(2,8);
            float arm = 18+step*23+57*cut+124*wind-34*hurt;
            Vector2 hand = shoulder + Rotate(new Vector2(0,-9),arm);
            float blade = -33+95*wind-73*cut+step*10+33*fall;
            transform.localScale = new Vector3(.09f*facing,.09f,.09f);
            foreach (Tile tile in tiles)
            {
                float w = tile.weight * influence;
                Vector2 p = tile.offset;
                float a = 0;
                switch (tile.part)
                {
                    case Part.FrontLeg:
                    case Part.RearLeg:
                        float side = tile.part == Part.FrontLeg ? 1 : -1;
                        a = (side*step*34+side*cut*15)*( .75f+.25f*w);
                        p = new Vector2(side*2.6f,10+Mathf.Max(0,side*Mathf.Cos(phase))*Mathf.Abs(step)*2*w)
                            + Rotate(p,a);
                        break;
                    default:
                        switch (tile.part)
                        {
                            case Part.Body:
                                p.x += .22f*w*breath;
                                p.y += .3f*w*breath;
                                break;
                            case Part.Helm:
                                p += new Vector2(1+.18f*w*breath,14.5f+.4f*breath);
                                break;
                            case Part.Scarf:
                                p += new Vector2(-3,10);
                                p.y += w*(1.7f*Mathf.Sin(clock*6-4*w)+2*cut-2*hurt);
                                break;
                            case Part.RearArm:
                                a = -19-step*30-32*cut;
                                p = new Vector2(-3,8)+Rotate(p,a*(.9f+.1f*w));
                                break;
                            case Part.FrontArm:
                                a = arm;
                                p = shoulder+Rotate(p,a);
                                p.x += .18f*w*step;
                                break;
                            case Part.Blade:
                                a = blade;
                                p = hand+Rotate(p,a);
                                p.x -= .32f*w*cut;
                                break;
                        }
                        p = hip+Rotate(p,lean);
                        a += lean;
                        break;
                }
                p.x += w*flex;
                a += w*flex*5f;
                if (tile.part == Part.Scarf) p.x += fall*w*8f;
                p = Rotate(p,fall*90)+Vector2.up*(6.8f*fall);
                tile.node.SetLocalPositionAndRotation(new Vector3(p.x,p.y,-.06f*(int)tile.part-.00012f*(tile.offset.y*12+tile.offset.x)),
                    Quaternion.Euler(0,0,a+fall*90));
            }
        }
    }
}
