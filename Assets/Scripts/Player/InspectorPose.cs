using UnityEngine;

internal sealed class InspectorPose
{
    private readonly struct Limb
    {
        private readonly Transform upper;
        private readonly Transform lower;
        internal Transform Upper => upper;
        internal Transform Lower => lower;
        internal readonly Transform End;

        internal Limb(Animator animator, HumanBodyBones a, HumanBodyBones b, HumanBodyBones c)
        {
            upper = animator.GetBoneTransform(a);
            lower = animator.GetBoneTransform(b);
            End = animator.GetBoneTransform(c);
        }

        internal void Rest(Vector3 upperDirection, Vector3 lowerDirection)
        {
            if (upper != null && lower != null && End != null)
            {
                Aim(upper, lower, upperDirection);
                Aim(lower, End, lowerDirection);
            }
        }

        internal void Reach(Vector3 goal, Vector3 bend, float weight)
        {
            if (upper == null || lower == null || End == null)
            {
                return;
            }

            Vector3 target = Vector3.Lerp(End.position, goal, weight);
            Vector3 origin = upper.position;
            float first = Vector3.Distance(origin, lower.position);
            float second = Vector3.Distance(lower.position, End.position);
            Vector3 direction = target - origin;
            if (direction.sqrMagnitude < .000001f || Mathf.Min(first, second) < .005f)
            {
                return;
            }

            direction.Normalize();
            float length = Mathf.Clamp(Vector3.Distance(origin, target), Mathf.Abs(first - second) + .001f,
                first + second - .002f);
            float along = (length * length + first * first - second * second) / (2f * length);
            Vector3 bendPlane = Vector3.ProjectOnPlane(bend, direction);
            if (bendPlane.sqrMagnitude < .0001f)
            {
                bendPlane = Vector3.ProjectOnPlane(lower.position - origin, direction);
            }
            bendPlane.Normalize();
            Vector3 elbow = origin + direction * along + bendPlane * Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Aim(upper, lower, elbow - origin);
            Aim(lower, End, origin + direction * length - lower.position);
        }

        private static void Aim(Transform bone, Transform child, Vector3 direction)
        {
            Vector3 current = child.position - bone.position;
            if (current.sqrMagnitude > .000001f && direction.sqrMagnitude > .000001f)
            {
                bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
            }
        }
    }

    private readonly struct BonePose
    {
        private readonly Vector3 position;
        private readonly Quaternion rotation;

        internal BonePose(Transform bone)
        {
            position = bone.localPosition;
            rotation = bone.localRotation;
        }

        internal void Apply(Transform bone) => bone.SetLocalPositionAndRotation(position, rotation);

        internal void BlendOnto(Transform bone, BonePose other, float amount)
        {
            bone.SetLocalPositionAndRotation(Vector3.Lerp(position, other.position, amount),
                Quaternion.Slerp(rotation, other.rotation, amount));
        }
    }

    private static readonly int RunningState = Animator.StringToHash("Base Layer.Running");
    private readonly Animator runner;
    private readonly Transform runnerHips;
    private readonly Transform runnerSpine;
    private readonly Limb runnerLeftArm;
    private readonly Limb runnerRightArm;
    private readonly Limb runnerLeftLeg;
    private readonly Limb runnerRightLeg;
    private Transform[] runnerBones;
    private BonePose[] fallenPose;
    private BonePose[] heldPose;
    private Vector3 fallenPosition;
    private Quaternion fallenRotation;
    private Transform captureAttachment;
    private Transform[] inspectorArmBones;
    private BonePose[] inspectorArmRest;

    internal bool CanHold => runnerHips != null && leftTarget != null && rightTarget != null &&
        leftArm.Upper != null && leftArm.Lower != null && leftArm.End != null &&
        rightArm.Upper != null && rightArm.Lower != null && rightArm.End != null &&
        runner.HasState(0, RunningState);

    private readonly Transform root;
    private readonly Transform hips;
    private readonly Transform spine;
    private readonly Transform leftTarget;
    private readonly Transform rightTarget;
    private readonly Limb leftArm;
    private readonly Limb rightArm;
    private readonly Transform leftIndex;
    private readonly Transform rightIndex;
    private readonly Limb leftLeg;
    private readonly Limb rightLeg;
    private Vector3 hipRootPosition;
    private Vector3 leftFoot;
    private Vector3 rightFoot;
    private Quaternion leftFootRotation;
    private Quaternion rightFootRotation;
    private Quaternion spineRotation;

    internal InspectorPose(Animator inspector, Animator runner)
    {
        root = inspector.transform;
        this.runner = runner;
        hips = inspector.GetBoneTransform(HumanBodyBones.Hips);
        spine = inspector.GetBoneTransform(HumanBodyBones.Spine);
        leftArm = new Limb(inspector, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
        rightArm = new Limb(inspector, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
        leftIndex = inspector.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
        rightIndex = inspector.GetBoneTransform(HumanBodyBones.RightIndexProximal);
        leftLeg = new Limb(inspector, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
        rightLeg = new Limb(inspector, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
        if (runner != null && runner.isHuman)
        {
            runnerHips = runner.GetBoneTransform(HumanBodyBones.Hips);
            runnerSpine = runner.GetBoneTransform(HumanBodyBones.Spine);
            runnerLeftArm = new Limb(runner, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand);
            runnerRightArm = new Limb(runner, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand);
            runnerLeftLeg = new Limb(runner, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            runnerRightLeg = new Limb(runner, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            leftTarget = runner.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightTarget = runner.GetBoneTransform(HumanBodyBones.RightUpperArm);
        }
    }

    internal void RestArms()
    {
        Vector3 down = -root.up;
        Vector3 relaxedForearm = down + root.forward * .18f;
        leftArm.Rest(down - root.right * .14f - root.forward * .04f, relaxedForearm);
        rightArm.Rest(down + root.right * .14f - root.forward * .04f, relaxedForearm);
    }

    internal void BeginHold(Vector3 heldFeet)
    {
        captureAttachment = new GameObject("Capture Attachment").transform;
        captureAttachment.SetParent(root, false);
        captureAttachment.SetPositionAndRotation(heldFeet, root.rotation);

        Transform visual = runner.transform;
        fallenPosition = visual.position;
        fallenRotation = visual.rotation;
        runnerBones = runnerHips.GetComponentsInChildren<Transform>();
        fallenPose = Snapshot(runnerBones);

        runner.applyRootMotion = false;
        runner.Play(RunningState, 0, 0f);
        runner.Update(0f);
        runner.enabled = false;
        visual.SetPositionAndRotation(captureAttachment.position, captureAttachment.rotation);

        // Build the held stance from Jake's proportions and plant both feet on the track.
        runnerHips.position -= root.up * .10f;
        if (runnerSpine != null)
        {
            runnerSpine.rotation = Quaternion.AngleAxis(12f, root.right) * runnerSpine.rotation;
        }
        runnerLeftArm.Rest(-root.up - root.right * .25f, root.forward + root.up * .3f);
        runnerRightArm.Rest(-root.up + root.right * .25f, root.forward + root.up * .3f);
        PlantRunnerFoot(runnerLeftLeg, -.14f, .08f);
        PlantRunnerFoot(runnerRightLeg, .14f, -.10f);
        heldPose = Snapshot(runnerBones);

        ApplyRunnerPose(0f);
        RestArms();
        inspectorArmBones = new[] { leftArm.Upper, leftArm.Lower, leftArm.End, rightArm.Upper, rightArm.Lower, rightArm.End };
        inspectorArmRest = Snapshot(inspectorArmBones);
        hipRootPosition = hips == null ? Vector3.zero : root.InverseTransformPoint(hips.position);
        spineRotation = spine == null ? Quaternion.identity : spine.localRotation;
        if (leftLeg.End != null)
        {
            leftFoot = root.InverseTransformPoint(leftLeg.End.position);
            leftFootRotation = Quaternion.Inverse(root.rotation) * leftLeg.End.rotation;
        }
        if (rightLeg.End != null)
        {
            rightFoot = root.InverseTransformPoint(rightLeg.End.position);
            rightFootRotation = Quaternion.Inverse(root.rotation) * rightLeg.End.rotation;
        }
    }

    internal Vector3 Torso(Vector3 runnerFeet)
    {
        return leftTarget != null && rightTarget != null
            ? (leftTarget.position + rightTarget.position) * .5f
            : runnerFeet + Vector3.up * .38f;
    }

    private static BonePose[] Snapshot(Transform[] bones)
    {
        var snapshot = new BonePose[bones.Length];
        for (int i = 0; i < snapshot.Length; i++)
        {
            snapshot[i] = new BonePose(bones[i]);
        }
        return snapshot;
    }

    private void PlantRunnerFoot(Limb leg, float side, float forward)
    {
        if (leg.End == null)
        {
            return;
        }

        Vector3 ankle = captureAttachment.position + root.right * side + root.forward * forward + root.up * .085f;
        leg.Reach(ankle, root.forward, 1f);
        // Preserve the model's ankle axes while flattening the foot against the track.
        Transform toes = runner.GetBoneTransform(side < 0f ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
        if (toes != null)
        {
            leg.End.rotation = Quaternion.FromToRotation(toes.position - leg.End.position,
                root.forward - root.up * .18f) * leg.End.rotation;
        }
    }

    private void ApplyRunnerPose(float lift)
    {
        runner.transform.SetPositionAndRotation(Vector3.Lerp(fallenPosition, captureAttachment.position, lift),
            Quaternion.Slerp(fallenRotation, captureAttachment.rotation, lift));
        for (int i = 0; i < runnerBones.Length; i++)
        {
            fallenPose[i].BlendOnto(runnerBones[i], heldPose[i], lift);
        }
    }

    internal void Hold(float weight, float lift)
    {
        ApplyRunnerPose(lift);
        Vector3 chest = Torso(captureAttachment.position);
        float torsoHeight = Vector3.Dot(chest - root.position, root.up);
        float crouch = Mathf.Clamp(1.08f - torsoHeight, .06f, .58f);
        if (hips != null)
        {
            hips.position = root.TransformPoint(hipRootPosition)
                + (root.forward * .095f - root.up * crouch) * weight;
        }
        if (spine != null)
        {
            spine.localRotation = spineRotation;
            spine.rotation = Quaternion.AngleAxis(Mathf.Lerp(9f, 43f, crouch / .58f) * weight, root.right) * spine.rotation;
        }
        PlantFoot(leftLeg, leftFoot, leftFootRotation);
        PlantFoot(rightLeg, rightFoot, rightFootRotation);

        for (int i = 0; i < inspectorArmBones.Length; i++)
        {
            inspectorArmRest[i].Apply(inspectorArmBones[i]);
        }
        Vector3 left = leftTarget == null ? chest - root.right * .15f : leftTarget.position;
        Vector3 right = rightTarget == null ? chest + root.right * .15f : rightTarget.position;
        if (Vector3.Dot(right - left, root.right) < 0f)
        {
            (left, right) = (right, left);
        }
        Grip(leftArm, leftIndex, left, -root.right, weight);
        Grip(rightArm, rightIndex, right, root.right, weight);
    }

    private void Grip(Limb arm, Transform index, Vector3 shoulder, Vector3 outside, float weight)
    {
        Vector3 wrist = shoulder - root.forward * .07f + outside * .035f + root.up * .045f;
        arm.Reach(wrist, outside - root.up * .65f, weight);
        if (index != null && arm.End != null)
        {
            Vector3 fingers = index.position - arm.End.position;
            Vector3 contact = shoulder - arm.End.position;
            if (fingers.sqrMagnitude > .000001f && contact.sqrMagnitude > .000001f)
            {
                Quaternion turn = Quaternion.FromToRotation(fingers, contact);
                arm.End.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * arm.End.rotation;
            }
        }
    }

    private void PlantFoot(Limb leg, Vector3 position, Quaternion rotation)
    {
        if (leg.End != null)
        {
            leg.Reach(root.TransformPoint(position), root.forward, 1f);
            leg.End.rotation = root.rotation * rotation;
        }
    }
}
