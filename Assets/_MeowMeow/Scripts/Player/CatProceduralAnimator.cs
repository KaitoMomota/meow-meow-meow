using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeowMeow
{
    [RequireComponent(typeof(CatController))]
    public class CatProceduralAnimator : MonoBehaviour
    {
        const float TwoPi = Mathf.PI * 2f;
        const float StrideLength = 1.3f;
        const float IdleDelay = 4f;
        const float LegExtension = 0.8f;
        const float HindFootAngle = 70f;
        const float DanceTempo = 1.3f;

        static readonly int IdleState = Animator.StringToHash("Idle");

        enum Rest { None, Limb, Head }

        class Bone
        {
            public readonly Transform T;
            public Rest Rest;

            readonly Quaternion restRot;
            readonly Vector3 restPos;
            Quaternion baseRot, appliedRot;
            Vector3 basePos, appliedPos;
            bool hasApplied;

            public Bone(Transform t)
            {
                T = t;
                restRot = t.localRotation;
                restPos = t.localPosition;
            }

            public void BeginFrame(float restWeight)
            {
                if (hasApplied)
                {
                    if (Quaternion.Angle(T.localRotation, appliedRot) < 0.001f) T.localRotation = baseRot;
                    if ((T.localPosition - appliedPos).sqrMagnitude < 1e-12f) T.localPosition = basePos;
                }

                if (restWeight > 0f)
                {
                    T.localRotation = Quaternion.Slerp(T.localRotation, restRot, restWeight);
                    T.localPosition = Vector3.Lerp(T.localPosition, restPos, restWeight);
                }

                baseRot = T.localRotation;
                basePos = T.localPosition;
            }

            public void EndFrame()
            {
                appliedRot = T.localRotation;
                appliedPos = T.localPosition;
                hasApplied = true;
            }

            public void Turn(float angle, Vector3 axis)
            {
                T.rotation = Quaternion.AngleAxis(angle, axis) * T.rotation;
            }
        }

        class Leg
        {
            public float Phase;
            public Bone Upper, Mid, Lower, Tip, Scap;
        }

        public event Action Footfall;

        CatController controller;
        Animator idleAnimator;

        readonly List<Bone> bones = new List<Bone>();
        readonly Dictionary<Transform, Bone> boneByTransform = new Dictionary<Transform, Bone>();
        readonly List<Bone> tail = new List<Bone>();
        readonly List<Transform> eyes = new List<Transform>();
        Leg[] frontLegs, hindLegs, legs;
        Bone body, spine1, spine2, spine3, spine4, hips, neck, head;

        Quaternion spine4RestRel;
        float shoulderRestHeight;
        float hindGroundHeight;
        float hindLegLength;

        Vector3 forward, right;
        float phase, dancePhase, tailTime;
        float moveWeight, airWeight, postureWeight, danceWeight, waitLookWeight;
        bool idleHeld;
        float idleTimer;

        void Start()
        {
            controller = GetComponent<CatController>();
            Transform[] all = GetComponentsInChildren<Transform>(true);

            Transform Find(string prefix) =>
                Array.Find(all, t => t.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

            Leg MakeLeg(float legPhase, string upper, string mid, string lower)
            {
                Bone lowerBone = GetBone(Find(lower));
                return new Leg
                {
                    Phase = legPhase,
                    Upper = GetBone(Find(upper)),
                    Mid = GetBone(Find(mid)),
                    Lower = lowerBone,
                    Tip = GetBone(lowerBone.T.GetChild(0)),
                };
            }

            body = GetBone(Find("j_body_"));
            spine1 = GetBone(Find("j_spine_1"));
            spine2 = GetBone(Find("j_spine_2"));
            spine3 = GetBone(Find("j_spine_3"));
            spine4 = GetBone(Find("j_spine_4"));
            hips = GetBone(Find("j_hips"));
            neck = GetBone(Find("j_neck_base"));
            head = GetBone(Find("j_head"));

            frontLegs = new[]
            {
                MakeLeg(0f, "j_l_humerous", "j_l_elbow", "j_l_wrist"),
                MakeLeg(0.5f, "j_r_humerous", "j_r_elbow", "j_r_wrist"),
            };
            frontLegs[0].Scap = GetBone(Find("j_l_scap"));
            frontLegs[1].Scap = GetBone(Find("j_r_scap"));

            hindLegs = new[]
            {
                MakeLeg(0.5f, "j_l_femur", "j_l_knee", "j_l_ankle"),
                MakeLeg(0f, "j_r_femur", "j_r_knee", "j_r_ankle"),
            };
            legs = new[] { frontLegs[0], frontLegs[1], hindLegs[0], hindLegs[1] };

            for (int i = 1; i <= 6; i++)
                tail.Add(GetBone(Find($"j_tail_{i}")));

            foreach (Transform t in head.T.GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("eye")) eyes.Add(t);

            foreach (Leg leg in frontLegs) MarkRest(leg.Scap.T, Rest.Limb);
            foreach (Leg leg in legs) MarkRest(leg.Upper.T, Rest.Limb);
            MarkRest(neck.T, Rest.Head);

            hindGroundHeight = float.MaxValue;
            foreach (Leg leg in hindLegs)
            {
                hindGroundHeight = Mathf.Min(hindGroundHeight, leg.Tip.T.position.y - transform.position.y);
                hindLegLength += Vector3.Distance(leg.Upper.T.position, leg.Mid.T.position)
                               + Vector3.Distance(leg.Mid.T.position, leg.Lower.T.position)
                               + Vector3.Distance(leg.Lower.T.position, leg.Tip.T.position);
            }
            hindLegLength /= hindLegs.Length;

            spine4RestRel = Quaternion.Inverse(transform.rotation) * spine4.T.rotation;
            shoulderRestHeight = Centre(frontLegs).y - transform.position.y;

            idleAnimator = GetComponentInChildren<Animator>();
            if (idleAnimator != null) HoldIdle();
        }

        void Update()
        {
            if (idleAnimator == null) return;

            bool still = controller.IsGrounded && controller.PlanarSpeed < 0.1f && !controller.IsDancing;
            float clipTime = idleAnimator.GetCurrentAnimatorStateInfo(0).normalizedTime;

            if (!still)
            {
                idleTimer = 0f;
                bool covered = Mathf.Min(moveWeight, postureWeight) > 0.95f || danceWeight > 0.95f;
                if (!idleHeld && (covered || clipTime >= 1f)) HoldIdle();
            }
            else if (idleHeld)
            {
                idleTimer += Time.deltaTime;
                if (idleTimer >= IdleDelay) PlayIdle();
            }
            else if (clipTime >= 1f)
            {
                HoldIdle();
            }
        }

        void PlayIdle()
        {
            idleHeld = false;
            idleTimer = 0f;
            idleAnimator.speed = 1f;
            idleAnimator.Play(IdleState, 0, 0f);
        }

        void HoldIdle()
        {
            idleHeld = true;
            idleTimer = 0f;
            idleAnimator.Play(IdleState, 0, 0f);
            idleAnimator.speed = 0f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float speed = controller.PlanarSpeed;
            bool grounded = controller.IsGrounded;
            bool dancing = controller.IsDancing;
            forward = transform.forward;
            right = transform.right;

            float targetMove = grounded ? Mathf.Clamp01(speed / 0.6f) : 0f;
            moveWeight = Approach(moveWeight, targetMove, 8f, dt);
            airWeight = Approach(airWeight, grounded ? 0f : 1f, 10f, dt);
            postureWeight = Approach(postureWeight, grounded ? targetMove : 1f, 6f, dt);
            danceWeight = Approach(danceWeight, dancing ? 1f : 0f, 6f, dt);
            waitLookWeight = Approach(waitLookWeight, idleHeld ? 1f : 0f, 5f, dt);
            dancePhase = danceWeight < 0.001f ? 0f : Mathf.Repeat(dancePhase + DanceTempo * dt, 1f);

            float groundWeight = moveWeight * (1f - airWeight);
            float standWeight = Mathf.Max(postureWeight, danceWeight);

            if (grounded)
            {
                float previous = phase;
                phase = Mathf.Repeat(phase + speed / StrideLength * dt, 1f);
                if (phase < previous && moveWeight > 0.5f && !dancing) Footfall?.Invoke();
            }

            float limbRest = Mathf.Max(moveWeight, airWeight, standWeight);
            float headRest = Mathf.Max(limbRest, waitLookWeight);
            foreach (Bone b in bones)
                b.BeginFrame(b.Rest == Rest.Limb ? limbRest : b.Rest == Rest.Head ? headRest : 0f);

            if (standWeight > 0.001f) Stand(standWeight);
            if (danceWeight > 0.001f) Dance(danceWeight);

            body.T.position += Vector3.up * (0.012f * groundWeight * Mathf.Cos(2f * TwoPi * phase));
            body.Turn(-Mathf.Clamp(controller.VerticalSpeed * 3f, -15f, 15f) * airWeight, right);

            float yaw = 4f * groundWeight * Mathf.Sin(TwoPi * phase);
            spine2.Turn(yaw, Vector3.up);
            spine3.Turn(-yaw * 0.5f, Vector3.up);

            if (headRest > 0.001f) LevelHead(headRest);

            float sprint = Mathf.InverseLerp(controller.WalkSpeed, controller.SprintSpeed, speed);
            float swing = Mathf.Lerp(28f, 40f, sprint);
            float flex = Mathf.Lerp(40f, 55f, sprint);
            foreach (Leg leg in frontLegs) Walk(leg, swing, flex, groundWeight, 35f);
            foreach (Leg leg in hindLegs) Walk(leg, swing, flex, groundWeight, -30f);

            WagTail(dt, standWeight);

            foreach (Bone b in bones) b.EndFrame();
        }

        void Walk(Leg leg, float swing, float flex, float groundWeight, float airSwing)
        {
            float p = Mathf.Repeat(phase + leg.Phase, 1f);
            float upper = Mathf.Sin(TwoPi * p) * swing * groundWeight + airSwing * airWeight;
            float mid = -(Mathf.Max(0f, Mathf.Cos(TwoPi * p)) * flex * groundWeight + 25f * airWeight);
            float lower = -0.6f * (upper + mid);

            float upperSign = ForwardSign(leg.Upper, leg.Mid);
            float midSign = ForwardSign(leg.Mid, leg.Lower);
            float lowerSign = ForwardSign(leg.Lower, leg.Tip);

            leg.Upper.Turn(upper * upperSign, right);
            leg.Mid.Turn(mid * midSign, right);
            leg.Lower.Turn(lower * lowerSign, right);
        }

        void Stand(float w)
        {
            Quaternion spine4Rot = spine4.T.rotation;
            Pitch(spine1, spine2.T, 0f, w);
            Pitch(spine2, spine3.T, 0f, w);
            Pitch(spine3, spine4.T, 0f, w);
            spine4.T.rotation = Quaternion.Slerp(spine4Rot, transform.rotation * spine4RestRel, w);

            float hipTarget = transform.position.y + hindGroundHeight + hindLegLength * LegExtension;
            body.T.position += Vector3.up * ((hipTarget - Centre(hindLegs).y) * w);
            LevelShoulders();

            PlantHindLegs(w);
            StraightenTail(-forward, w);
        }

        void Dance(float w)
        {
            float beat = 0.5f - 0.5f * Mathf.Cos(TwoPi * dancePhase);
            float hop = 0.03f * Mathf.Abs(Mathf.Sin(TwoPi * dancePhase)) * w;

            Pitch(spine1, spine2.T, 75f, w);
            Pitch(spine2, spine3.T, 80f, w);
            Pitch(spine3, spine4.T, 85f, w);

            hips.Turn(-15f * w, right);
            PlantHindLegs(w);

            float upperAngle = Mathf.Lerp(155f, 85f, beat);
            float foreAngle = Mathf.Lerp(155f, 15f, beat);
            foreach (Leg leg in frontLegs)
            {
                float side = SideOf(leg);
                Vector3 upperDir = ArmDirection(upperAngle, side);
                Vector3 foreDir = ArmDirection(foreAngle, side);

                Quaternion lift = Quaternion.FromToRotation(leg.Mid.T.position - leg.Upper.T.position, upperDir);
                leg.Scap.T.rotation = Quaternion.Slerp(Quaternion.identity, lift, 0.6f * w) * leg.Scap.T.rotation;

                Aim(leg.Upper, leg.Mid.T, upperDir, w);
                Aim(leg.Mid, leg.Lower.T, foreDir, w);
                Aim(leg.Lower, leg.Tip.T, foreDir, w);
            }

            foreach (Leg leg in hindLegs)
                leg.Upper.Turn(SideOf(leg) * 22f * beat * w, forward);

            float feetY = (hindLegs[0].Tip.T.position.y + hindLegs[1].Tip.T.position.y) / 2f;
            float groundCorrection = (transform.position.y + hindGroundHeight - feetY) * w;
            body.T.position += Vector3.up * (groundCorrection + hop);

            float tailRad = -15f * Mathf.Deg2Rad;
            StraightenTail((-forward * Mathf.Cos(tailRad) + Vector3.up * Mathf.Sin(tailRad)).normalized, w);
        }

        void PlantHindLegs(float w)
        {
            float footRad = HindFootAngle * Mathf.Deg2Rad;

            foreach (Leg leg in hindLegs)
            {
                Vector3 hip = leg.Upper.T.position;
                float thigh = SideLength(leg.Mid.T.position - hip);
                float shin = SideLength(leg.Lower.T.position - leg.Mid.T.position);
                float meta = SideLength(leg.Tip.T.position - leg.Lower.T.position);

                Vector2 ball = new Vector2(0f, transform.position.y + hindGroundHeight - hip.y);
                Vector2 hock = ball + new Vector2(-Mathf.Cos(footRad), Mathf.Sin(footRad)) * meta;

                float hockAngle = Mathf.Atan2(hock.y, hock.x);
                float dist = Mathf.Clamp(hock.magnitude, Mathf.Abs(thigh - shin) + 1e-3f, thigh + shin - 1e-3f);
                hock = Direction(hockAngle) * dist;

                float cosA = Mathf.Clamp((thigh * thigh + dist * dist - shin * shin) / (2f * thigh * dist), -1f, 1f);
                float thighAngle = hockAngle + Mathf.Acos(cosA);
                Vector2 toHock = hock - Direction(thighAngle) * thigh;
                float shinAngle = Mathf.Atan2(toHock.y, toHock.x);

                Pitch(leg.Upper, leg.Mid.T, thighAngle * Mathf.Rad2Deg, w);
                Pitch(leg.Mid, leg.Lower.T, shinAngle * Mathf.Rad2Deg, w);
                Pitch(leg.Lower, leg.Tip.T, -HindFootAngle, w);
                Pitch(leg.Tip, leg.Tip.T.GetChild(0), 0f, w);
            }
        }

        void LevelShoulders()
        {
            Vector3 pivot = spine1.T.position;
            Vector3 d = Centre(frontLegs) - pivot;
            float len = SideLength(d);

            float targetUp = Mathf.Clamp(transform.position.y + shoulderRestHeight - pivot.y, -len * 0.95f, len * 0.95f);
            float current = Mathf.Atan2(d.y, Vector3.Dot(d, forward)) * Mathf.Rad2Deg;
            float desired = Mathf.Asin(targetUp / len) * Mathf.Rad2Deg;
            spine1.Turn(current - desired, right);
        }

        void LevelHead(float w)
        {
            Vector3 eyeCentre = Vector3.zero;
            foreach (Transform eye in eyes) eyeCentre += eye.position;
            eyeCentre /= eyes.Count;

            float delta = PitchError(head.T.position, eyeCentre, 0f) * w;
            neck.Turn(-delta * 0.4f, right);
            head.Turn(-delta * 0.6f, right);
        }

        void WagTail(float dt, float stand)
        {
            float strideFrequency = controller.PlanarSpeed / StrideLength * 0.5f;
            tailTime += Mathf.Lerp(0.35f, Mathf.Max(0.35f, strideFrequency), moveWeight) * dt;

            float sway = Mathf.Lerp(9f, 8f, moveWeight);
            float bob = 3f * moveWeight;
            int curlFrom = tail.Count / 2;
            float curl = 35f / curlFrom * stand;

            for (int i = 0; i < tail.Count; i++)
            {
                float t = tailTime - i * 0.12f;
                float weight = Mathf.Lerp(0.4f, 1f, (float)i / (tail.Count - 1));
                tail[i].Turn(Mathf.Sin(TwoPi * t) * sway * weight, Vector3.up);
                tail[i].Turn(Mathf.Sin(2f * TwoPi * t) * bob * weight, right);
                if (i >= curlFrom) tail[i].Turn(curl, right);
            }
        }

        void StraightenTail(Vector3 direction, float w)
        {
            for (int i = 0; i < tail.Count - 1; i++)
                Aim(tail[i], tail[i + 1].T, direction, w);
        }

        Bone GetBone(Transform t)
        {
            if (boneByTransform.TryGetValue(t, out Bone bone)) return bone;
            bone = new Bone(t);
            boneByTransform[t] = bone;
            bones.Add(bone);
            return bone;
        }

        void MarkRest(Transform root, Rest rest)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GetBone(t).Rest = rest;
        }

        void Pitch(Bone bone, Transform child, float targetDeg, float w)
        {
            bone.Turn(-PitchError(bone.T.position, child.position, targetDeg) * w, right);
        }

        float PitchError(Vector3 from, Vector3 to, float targetDeg)
        {
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-10f) return 0f;
            float current = Mathf.Atan2(d.y, Vector3.Dot(d, forward)) * Mathf.Rad2Deg;
            return Mathf.DeltaAngle(current, targetDeg);
        }

        static void Aim(Bone bone, Transform child, Vector3 direction, float w)
        {
            Vector3 current = child.position - bone.T.position;
            if (current.sqrMagnitude < 1e-10f) return;
            Quaternion delta = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(current, direction), w);
            bone.T.rotation = delta * bone.T.rotation;
        }

        float ForwardSign(Bone bone, Bone child)
        {
            Vector3 d = child.T.position - bone.T.position;
            if (d.sqrMagnitude < 1e-10f) return 1f;
            Vector3 nudged = Quaternion.AngleAxis(5f, right) * d;
            return Vector3.Dot(nudged - d, forward) >= 0f ? 1f : -1f;
        }

        Vector3 ArmDirection(float angleDeg, float side)
        {
            float a = angleDeg * Mathf.Deg2Rad;
            return (Vector3.up * Mathf.Cos(a) + right * (side * Mathf.Sin(a)) + forward * 0.5f).normalized;
        }

        float SideOf(Leg leg)
        {
            return Vector3.Dot(leg.Upper.T.position - transform.position, right) >= 0f ? 1f : -1f;
        }

        float SideLength(Vector3 v)
        {
            float f = Vector3.Dot(v, forward);
            return Mathf.Sqrt(f * f + v.y * v.y);
        }

        static Vector3 Centre(Leg[] group)
        {
            Vector3 sum = Vector3.zero;
            foreach (Leg leg in group) sum += leg.Upper.T.position;
            return sum / group.Length;
        }

        static Vector2 Direction(float radians)
        {
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }

        static float Approach(float current, float target, float rate, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-rate * dt));
        }
    }
}
