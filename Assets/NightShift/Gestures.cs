using UnityEngine;
using static UnityEngine.Mathf;

public partial class FighterRig
{
    // Sample after the normal street pose. Feet stay on their walking or idle tracks.
    public void Gesture(int id, float t)
    {
        if (t <= 0 || t >= 1) return;
        if (id == 1) { HomePose(15, t); return; }
        if (id == 2) { HomePose(14, t); return; }
        float weight = Ease(Min(t, 1-t) / .22f);
        float wave = Sin(4*PI*t), beat = Sin(8*PI*t);
        float toss = Ease((t-.43f)/.19f);
        float lean = 0, twist = 0, nod = 0;
        switch (id)
        {
            case 0: lean = -14; nod = -23 + 3*beat; break;
            case 3: lean = 3; nod = 8 - 4*wave; break;
            case 6: twist = 13; nod = 5*wave; break;
            case 7: twist = 29*wave; nod = 3; break;
            case 8: lean = -4-13*toss; twist = 20-37*toss; nod = -18; break;
            case 9: case 10: case 11: case 19: lean = -5; nod = -22+4*wave; break;
            case 12: lean = -8; twist = 23*wave; nod = -5; break;
            case 13: twist = 9; nod = 2+6*wave; break;
            case 20: twist = -21; lean = -9; break;
            default: return;
        }

        Vector3 hip = hips.localPosition;
        var rot = Quaternion.Slerp(spine.localRotation,Quaternion.Euler(0,twist,lean),weight);
        spine.localRotation = rot;
        Vector3 skull = hip + rot*(Y*.728f + X*.048f);
        neck.SetLocalPositionAndRotation(hip + rot*(Y*.605f + X*.024f),rot*Quaternion.Euler(0,0,-18));
        head.SetLocalPositionAndRotation(skull,Quaternion.Slerp(head.localRotation,
            Quaternion.Euler(0,twist*.45f,nod),weight));

        for (int i=0; i<2; i++)
        {
            var l = sides[i];
            int s = i*2-1;
            Vector3 shoulder = hip + rot*(Y*.473f + Z*(s*.203f*build));
            Vector3 target = l.fist.localPosition;
            switch (id)
            {
                case 0: // Chop against a steady supporting hand.
                    target = hip + new Vector3(.48f, i==0 ? .23f+.105f*beat : .1f, .12f*s);
                    break;
                case 3: // Sip, then lower the cup.
                    if (i==0) target = skull + new Vector3(.19f,-.11f-.04f*wave,-.05f);
                    else target = hip + new Vector3(.16f,.08f,.24f);
                    break;
                case 6:
                    if (i==0) target = shoulder + new Vector3(.29f,.41f,-.09f+.14f*beat);
                    break;
                case 7:
                    target = shoulder + rot*new Vector3(.34f,.02f+.16f*s*wave,.41f*s);
                    break;
                case 8:
                    if (i==0) target = hip + Vector3.Lerp(new Vector3(.3f,.34f+.08f*beat,-.22f),
                        new Vector3(.78f,.13f,-.13f),toss);
                    break;
                case 9: case 10: case 11: case 19:
                    // Hold the phone and tap the order or swipe to read.
                    target = hip + (i==0 ? new Vector3(.42f,.4f,-.07f)
                        : new Vector3(.33f+.04f*beat,.45f+(id==19?.11f:.03f)*wave,.062f));
                    break;
                case 12:
                    float punch = Ease(Max(0,s*wave));
                    target = Vector3.Lerp(skull+new Vector3(.19f,-.13f,s*.15f),
                        shoulder+new Vector3(.65f,.08f,-s*.09f),punch);
                    break;
                case 13:
                    target = i==0 ? skull + new Vector3(.14f,-.145f,-.04f)
                        : hip + new Vector3(.22f,.29f,-.1f);
                    break;
                case 20:
                    if (i==0) target = hip + new Vector3(.5f-.19f*wave,.17f-.08f*wave,-.19f);
                    break;
            }
            Vector3 hand = shoulder + Vector3.ClampMagnitude(
                Vector3.Lerp(l.fist.localPosition,target,weight)-shoulder,.656f);
            Vector3 elbow = Joint(shoulder,hand,rot*new Vector3(-.6f,-1,.46f*s),.33f);
            Bone(l.arm,elbow,shoulder);
            Bone(l.forearm,hand,elbow);
            l.fist.SetLocalPositionAndRotation(hand,Quaternion.FromToRotation(X,hand-elbow));
        }
    }
}
