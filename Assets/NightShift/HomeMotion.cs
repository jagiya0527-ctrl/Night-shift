using UnityEngine;
using static UnityEngine.Mathf;

public partial class FighterRig
{
    // Called after the ordinary idle pose. The root stays on the walkable floor.
    // For sleep, face +X along the mattress towards its foot and pass its top centre.
    // For TV, stand .57m ahead of the chair, face the screen and pass the seat centre.
    public void HomePose(int action, float t, Vector3? surface = null)
    {
        if (action < 14 || action > 18 || t <= 0 || t >= 1) return;
        bool lying = action == 14 && surface.HasValue;
        bool sitting = action == 17 && surface.HasValue;
        float edge = Min(t, 1 - t);
        float w = Ease(edge / (lying || sitting ? .3f : .2f));
        float wave = Sin(4 * PI * t);
        float beat = .5f - .5f * Cos(4 * PI * t);
        float scrub = Sin(12 * PI * t);
        float lean = 0, turn = 0, nod = 0;
        Vector3 hip = hips.localPosition;
        switch (action)
        {
            case 14:
                if (lying)
                {
                    Vector3 rest = root.InverseTransformPoint(surface.Value) + Y * .147f;
                    hip = Vector3.Lerp(hip, rest, Ease(edge / .22f));
                    lean = 90 - 1.2f * wave;
                    nod = 79;
                }
                else { lean = 6; nod = 12; }
                break;
            case 15: lean = -6 - 4 * beat; nod = -14 - 9 * wave; break;
            case 16: lean = -11; turn = 5 * scrub; nod = -18 + 3 * scrub; break;
            case 17:
                if (sitting)
                    hip = Vector3.Lerp(hip, root.InverseTransformPoint(surface.Value) + Y * .12f, w);
                lean = 4; turn = -6; nod = -4 + 2 * wave; break;
            case 18: lean = -3 - 4 * beat; turn = 9 * wave; nod = 4 * scrub; break;
        }
        Quaternion rot = Quaternion.Euler(0, turn * w, lean * w);
        if (sitting) rot *= Quaternion.Euler(0, 0, -24 * Sin(PI * w));
        hips.SetLocalPositionAndRotation(hip, Quaternion.Euler(0, 0, lying ? 90 * w : 0));
        spine.SetLocalPositionAndRotation(hip, rot);
        Vector3 skull = hip + rot * (Y * .728f + X * .048f);
        neck.SetLocalPositionAndRotation(hip + rot * (Y * .605f + X * .024f),
            rot * Quaternion.Euler(0, 0, -18));
        head.SetLocalPositionAndRotation(skull, Quaternion.Euler(0, turn * .5f * w, nod * w));
        for (int i = 0; i < 2; i++)
        {
            var l = sides[i];
            int s = i * 2 - 1;
            if (sitting)
            {
                Vector3 socket = hip + Z * (s * .089f * build);
                Vector3 ankle = l.foot.localPosition;
                Vector3 knee = Joint(socket, ankle, X + Z * (.18f * s), .438f);
                Bone(l.thigh, knee, socket);
                Bone(l.shin, ankle, knee);
            }
            if (lying)
            {
                Vector3 socket = hip + Z * (s * .089f * build);
                Vector3 ankle = Vector3.Lerp(l.foot.localPosition,
                    hip + new Vector3(.866f, -.04f, s * .11f), w);
                ankle = socket + Vector3.ClampMagnitude(ankle - socket, .876f);
                Vector3 knee = Joint(socket, ankle, X * (1 - w) + Y * w + Z * (.17f * s), .438f);
                Bone(l.thigh, knee, socket);
                Bone(l.shin, ankle, knee);
                l.foot.SetLocalPositionAndRotation(ankle, Quaternion.Euler(0, -6 * s, w * 82));
            }
            Vector3 shoulder = hip + rot * (Y * .473f + Z * (s * .203f * build));
            Vector3 goal;
            switch (action)
            {
                case 14:
                    goal = lying ? hip + rot * new Vector3(.19f, .24f + .05f * s, .064f * s)
                        : shoulder + new Vector3(.16f, .53f, .09f * s);
                    break;
                case 15:
                    // One palm supports breakfast while the other lifts each bite.
                    goal = hip + new Vector3(.37f, .29f, .08f * s);
                    if (s < 0) goal = Vector3.Lerp(goal, skull + new Vector3(.15f, -.106f, -.04f), Ease(beat));
                    break;
                case 16:
                    goal = skull + new Vector3(.025f + .065f * s * scrub, .1f + .03f * scrub, s * .106f);
                    break;
                case 17:
                    goal = hip + new Vector3(.18f, .3f + .06f * s, -.16f * s);
                    break;
                default:
                    float gesture = .5f + .5f * s * wave;
                    goal = hip + new Vector3(.27f + .25f * gesture, .22f + .23f * gesture, s * .21f);
                    break;
            }
            Vector3 hand = Vector3.Lerp(l.fist.localPosition, goal, w);
            hand = shoulder + Vector3.ClampMagnitude(hand - shoulder, .656f);
            Vector3 pole = rot * new Vector3(lying ? -.1f : -.6f, -1, s * (action == 16 ? 1.4f : .35f));
            Vector3 elbow = Joint(shoulder, hand, pole, .33f);
            Bone(l.arm, elbow, shoulder);
            Bone(l.forearm, hand, elbow);
            l.fist.SetLocalPositionAndRotation(hand, Quaternion.FromToRotation(X, hand - elbow));
        }
    }
}
