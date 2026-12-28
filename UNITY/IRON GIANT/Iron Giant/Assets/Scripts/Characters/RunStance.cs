using UnityEngine;

internal static class RunStance
{
    // Constrain the lateral part of the retargeted swing, preserving toe orientation.
    public static void Apply(Animator animator, float weight)
    {
        if (weight <= 0 || !animator || !animator.isHuman || !animator.isInitialized || Time.timeScale <= 0) return;
        var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        var right = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        if (!left || !right) return;
        Vector3 lateral = animator.transform.right;
        Vector3 center = (left.position + right.position) * .5f;
        float width = Vector3.Distance(left.position,right.position);
        Align(left, animator.GetBoneTransform(HumanBodyBones.LeftFoot), -lateral);
        Align(right, animator.GetBoneTransform(HumanBodyBones.RightFoot), lateral);

        void Align(Transform thigh,Transform foot,Vector3 outward)
        {
            if (!foot) return;
            Vector3 leg = foot.position - thigh.position;
            float offset = Vector3.Dot(foot.position-center,outward);
            float desired = Mathf.Clamp(Mathf.Lerp(offset,width*.39f,.68f),width*.27f,width*.62f);
            var sole = foot.rotation;
            var correction = Quaternion.FromToRotation(leg,leg+outward*(desired-offset));
            thigh.rotation = Quaternion.Slerp(Quaternion.identity,correction,weight)*thigh.rotation;
            foot.rotation = sole;
        }
    }
}