using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Armor = UpgradeManager.GiantVariant;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(120)]
public class IronGiantCannon : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private GameObject armorModel;
    [SerializeField] private Key fireKey = Key.C;
    [SerializeField] private Key warArmKey = Key.Q;

    private static readonly int ShotState = Animator.StringToHash("Base Layer.CannonShot");
    private static readonly int PunchState = Animator.StringToHash("Base Layer.MeleePunch");
    private IronGiantMovement movement;
    internal GameObject ArmorSource=>armorModel;
    private bool warDeployed;
    private bool rightNext;
    private float nextAttack;
    private InputAction melee;
    private IEnumerator attack;
    private float aimBlend;
    private bool ranged;
    private float followThrough;
    private Vector3 releaseDirection;
    ArmorDeployment deployment;
    private bool LeftReady => warDeployed && UpgradeManager.HasArmor(Armor.LeftArmWar) && (!deployment || deployment.Ready(Armor.LeftArmWar));
    private bool RightReady => warDeployed && UpgradeManager.HasArmor(Armor.RightArm) && (!deployment || deployment.Ready(Armor.RightArm));
    public bool HasRangedArm => isActiveAndEnabled && (LeftReady || RightReady);
    internal bool EyeSelected {get;set;}
    private bool Aiming => HasRangedArm && !EyeSelected && GameControls.SteadyAim;

    private Vector3 outletInHand;
    private bool outletChecked;

    // Cylinder.006 is the rigid ring at the end of the left assembly.
    // The outlet is weighted to one bone. Bind space includes the FBX scale once.
    internal static Vector3 Outlet(SkinnedMeshRenderer ring){
        if(!ring || !ring.sharedMesh || ring.sharedMesh.bindposeCount!=1)return Vector3.zero;
        return ring.sharedMesh.bindposes[0].MultiplyPoint3x4(ring.sharedMesh.bounds.center);
    }
    internal Armor Deployed=>warDeployed?UpgradeManager.Equipped:Armor.Normal;
    private void CacheOutlet(Transform hand)
    {
        outletChecked = true;
        foreach (var part in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (part.name != "Cylinder.006" || !part.sharedMesh) continue;
            if(part.bones[0]==hand)outletInHand=Outlet(part);
            break;
        }
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f) return;
        bool holding = Time.time < followThrough && attack == null && !Aiming;
        bool pose = movement && movement.HasControl && (attack == null ? (Aiming || holding) : ranged);
        aimBlend = Mathf.MoveTowards(aimBlend, pose ? 1f : 0f, Time.deltaTime * 6f);
        if (aimBlend > 0 && animator && animator.isHuman)
        {
            var cam = Camera.main;
            var forward = holding ? releaseDirection : cam ? cam.transform.forward : transform.forward;
            var flat = Vector3.ProjectOnPlane(forward,Vector3.up);
            if (pose && flat.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flat), 540f*Time.deltaTime);
            if (LeftReady) Reach(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,forward);
            if (RightReady) Reach(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,forward);
        }
        // Sample the charge and release only after the animated hands have their final pose.
        if (attack != null && !attack.MoveNext()) attack = null;
    }

    private void Reach(HumanBodyBones shoulder, HumanBodyBones elbow, HumanBodyBones wrist, Vector3 forward)
    {
        var a = animator.GetBoneTransform(shoulder);
        var b = animator.GetBoneTransform(elbow);
        var c = animator.GetBoneTransform(wrist);
        if (!a || !b || !c) return;
        // Keep the elbow outside the torso silhouette, even at a steep camera pitch.
        // Aligning both segments with the view collapses their screen projection.
        float side=wrist==HumanBodyBones.LeftHand?-1:1;
        var outward=transform.right*side;
        var shoulderPose=(transform.forward*.68f+outward*.82f+forward*.28f-Vector3.up*.29f).normalized;
        var forearmPose=wrist==HumanBodyBones.LeftHand?forward:(forward+outward*.13f+transform.forward*.19f).normalized;
        a.rotation = Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(b.position-a.position,shoulderPose),aimBlend)*a.rotation;
        b.rotation = Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(c.position-b.position,forearmPose),aimBlend)*b.rotation;
        if (wrist != HumanBodyBones.LeftHand) return;
        if (!outletChecked) CacheOutlet(c);
        if (outletInHand.sqrMagnitude > .00001f)
        {
            var axis = c.TransformVector(outletInHand);
            c.rotation = Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(axis,forward),aimBlend)*c.rotation;
        }
    }
    [SerializeField, Range(.15f,.9f)] private float plasmaRelease = 58f/152f;
    private PlasmaCharge charge;
    private void ClearCharge()
    {
        if(!charge)return;
        charge.gameObject.SetActive(false);
        Destroy(charge.gameObject);
        charge=null;
    }

    private enum AttackKind { Punch, Explosive, Plasma }

    private void Awake()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        movement = GetComponent<IronGiantMovement>();
        melee = new InputAction("Melee", InputActionType.Button, "<Mouse>/leftButton");
    }

    internal void StowForBook(){
        warDeployed=false;
        RefreshArmor();
    }

    internal void EquipOwned(Armor parts){
        GetComponent<BookGiantSkin>()?.Wear(false);
        EyeSelected=false;
        var inv=UpgradeManager.Instance;
        if(attack!=null)return;
#if UNITY_EDITOR
        if(UpgradeManager.TestingGear){
            UpgradeManager.Preview(parts);
            warDeployed=true;
            RefreshArmor();
            return;
        }
#endif
        if(!inv || (inv.Purchased & parts)!=parts)return;
        inv.UnlockAndEquip(parts);
        warDeployed=true;
        RefreshArmor();
    }

    public void RefreshArmor() => ShowArmor(transform, armorModel, UpgradeManager.Equipped, warDeployed);

    private void OnEnable()
    {
        melee ??= new InputAction("Melee",InputActionType.Button,"<Mouse>/leftButton");
        melee.Enable();
        warDeployed = true;
        RefreshArmor();
        foreach(var skin in GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            skin.updateWhenOffscreen=true;
            skin.allowOcclusionWhenDynamic=false;
        }
    }

    private void OnDisable()
    {
        ClearCharge();
        melee?.Disable();
        followThrough = 0;
        aimBlend = 0;
        if (attack != null)
        {
            aimBlend = 0;
            attack = null;
        }
    }

    private void OnDestroy() => melee?.Dispose();

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (!movement || !movement.HasControl || Time.timeScale <= 0f) return;
        bool click = !GameControls.PartnerPointer && melee?.WasPressedThisFrame() == true;
        if (click && GameControls.SteadyAim && !Aiming)return;
        if (click && !Aiming) { BeginAttack(AttackKind.Punch); return; }
        var variant = UpgradeManager.Equipped;
#if UNITY_EDITOR
        if(UpgradeManager.TestingGear && variant==Armor.Normal && keyboard?.qKey.wasPressedThisFrame==true){
            EquipOwned(Armor.FullArmor);
            return;
        }
#endif
        if (variant != Armor.Normal && attack == null && keyboard != null && keyboard[warArmKey].wasPressedThisFrame)
        {
            GetComponent<BookGiantSkin>()?.Wear(false);
            warDeployed = !warDeployed;
            if (warDeployed) StreetSignals.Emit(this, StreetSignals.Kind.War, transform.position);
            ShowArmor(transform, armorModel, variant, warDeployed);
        }

        if (click || (keyboard != null && keyboard[fireKey].wasPressedThisFrame))
            RequestRangedAttack();
    }

    private void RequestRangedAttack()
    {
        if (!HasRangedArm) return;
        bool right=RightReady && (rightNext || !LeftReady);
        BeginAttack(right ? AttackKind.Explosive : AttackKind.Plasma);
    }

    internal static void ShowArmor(Transform root, GameObject armorModel, Armor parts, bool leftDeployed)
    {
        Transform visual = root.Find("IronGiant_Player_LeftArmWar_Visual");
        if (!visual) return;
        var change=root.GetComponent<ArmorDeployment>();
        if(!change && parts!=Armor.Normal)change=root.gameObject.AddComponent<ArmorDeployment>();
        var gun=root.GetComponent<IronGiantCannon>();
        if(gun)gun.deployment=change;
        if(change)change.Configure(visual,armorModel,parts,leftDeployed);
        else ApplyParts(root,armorModel,parts,leftDeployed);
        SiegeArmor.Set(root,(parts & Armor.FullArmor)==Armor.FullArmor,leftDeployed);
    }

    internal static void ApplyParts(Transform root,GameObject armorModel,Armor parts,bool leftDeployed)
    {
        Transform visual=root.Find("IronGiant_Player_LeftArmWar_Visual");
        if(!visual)return;

        bool left = leftDeployed && (parts & Armor.LeftArmWar) != 0;
        bool right = (parts & Armor.RightArm) != 0;
        bool legs = (parts & Armor.Legs) != 0;
        // The War marker has no vertices. Its visible assembly lives under PlasmaCanon.
        SetVisual(visual, "PlasmaCanon", left);
        SetVisual(visual, "LeftArm_WarMode", left);
        SetVisual(visual, "LeftArm.001", !left);
        SetVisual(visual, "LeftArm.002", left);

        Transform imported = visual.Find("Modular Armor");
        if (!imported && armorModel && (right || legs))
            imported = BuildArmor(visual, armorModel);
        if (!imported) return;

        bool hasRight = imported.Find("RightCanon");
        bool hasLegs = imported.Find("LeftShin") && imported.Find("RightShin");
        SetVisual(visual, "RightArm.001", !right || !hasRight);
        SetVisual(visual, "LeftLeg", !legs || !hasLegs);
        SetVisual(visual, "RightLeg", !legs || !hasLegs);
        foreach (Transform piece in imported)
            piece.gameObject.SetActive(Category(piece.name) == Armor.RightArm ? right && hasRight : legs && hasLegs);
    }

    private static Transform BuildArmor(Transform visual, GameObject source)
    {
        Transform container = new GameObject("Modular Armor").transform;
        container.SetParent(visual, false);
        container.gameObject.layer = visual.gameObject.layer;
        var bones = new Dictionary<string, Transform>(StringComparer.Ordinal);
        foreach (var bone in visual.GetComponentsInChildren<Transform>(true))
            if (bone.name.StartsWith("mixamorig:", StringComparison.Ordinal))
                bones.TryAdd(bone.name, bone);

        foreach (var original in source.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (Category(original.name) == Armor.Normal) continue;
            Transform[] mapped = original.bones;
            bool complete = true;
            for (int i = 0; i < mapped.Length; i++)
            {
                if (!mapped[i] || !bones.TryGetValue(mapped[i].name, out mapped[i]))
                {
                    complete = false;
                    break;
                }
            }
            if (!complete) continue;

            var piece = new GameObject(original.name) { layer = visual.gameObject.layer };
            piece.transform.SetParent(container, false);
            piece.transform.localPosition = original.transform.localPosition;
            piece.transform.localRotation = original.transform.localRotation;
            piece.transform.localScale = original.transform.localScale;
            var skin = piece.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = original.sharedMesh;
            skin.bones = mapped;
            if (original.rootBone && bones.TryGetValue(original.rootBone.name, out var rootBone))
                skin.rootBone = rootBone;
            skin.localBounds = original.localBounds;
            skin.updateWhenOffscreen = true;
            skin.allowOcclusionWhenDynamic=false;
            var slots=original.sharedMaterials;
            for(int i=0;i<slots.Length;i++)slots[i]=GiantAppearance.Shared.metal;
            skin.sharedMaterials=slots;
        }
        return container;
    }

    private static Armor Category(string name)
    {
        if (name is "RightArm" or "RightArm.002" or "RightForeArm" or "RightForeArm.001" or "RightCanon" or "RightCanon.001" or "RightHand")
            return Armor.RightArm;
        if (name.Contains("Foot") || name.EndsWith("Calf", StringComparison.Ordinal) || name.EndsWith("Shin", StringComparison.Ordinal))
            return Armor.Legs;
        return Armor.Normal;
    }

    private static void SetVisual(Transform root, string name, bool enabled)
    {
        Transform part = root.Find(name);
        if (part) part.gameObject.SetActive(enabled);
    }

    private void BeginAttack(AttackKind kind)
    {
        if (attack != null || !animator || Time.time < nextAttack) return;
        int state = kind == AttackKind.Punch ? PunchState : ShotState;
        if (!animator.HasState(0, state)) return;
        nextAttack = Time.time + 0.8f;
        if(kind!=AttackKind.Plasma)StreetSignals.Emit(this, StreetSignals.Kind.Shot, transform.position);
        animator.CrossFadeInFixedTime(state, 0.08f, 0, 0);
        ranged = kind != AttackKind.Punch;
        attack = WaitForImpact(kind, state);
    }

    private IEnumerator WaitForImpact(AttackKind kind, int state)
    {
        yield return null;
        float deadline=Time.time+2f;
        bool entered=false;
        bool plasma=kind==AttackKind.Plasma;
        float release=plasma?plasmaRelease:kind==AttackKind.Punch ? .32f:.4f;
        Transform hand=null, elbow=null;
        if(plasma && animator.isHuman)
        {
            hand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
            elbow=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        }
        while(movement.HasControl && Time.time<deadline)
        {
            // On repeated shots the outgoing clip has the same hash and has already
            // crossed its release frame. Track the incoming playhead during the blend.
            var frame=animator.GetCurrentAnimatorStateInfo(0);
            if (animator.IsInTransition(0))
            {
                var incoming=animator.GetNextAnimatorStateInfo(0);
                if (incoming.fullPathHash==state) frame=incoming;
            }
            if(frame.fullPathHash!=state)
            {
                if(entered)break;
                yield return null;
                continue;
            }
            if(!entered)
            {
                entered=true;
                deadline=Time.time+Mathf.Max(2,frame.length*2);
            }
            Vector3? emission=null;
            Vector3? plasmaAxis=null;
            if(plasma && !warDeployed)break;
            if(plasma && hand && elbow)
            {
                if(!charge)charge=new GameObject("Plasma charge").AddComponent<PlasmaCharge>();
                var tube = hand.TransformVector(outletInHand);
                if (tube.sqrMagnitude < .00001f) tube = (hand.position-elbow.position)*1.4f;
                plasmaAxis = tube.normalized;
                emission=charge.Draw(hand.position,tube,Mathf.Clamp01(frame.normalizedTime/release));
            }
            if(frame.normalizedTime>=release)
            {
                if(kind==AttackKind.Punch)HitNearby();
                else
                {
                    if(plasma)StreetSignals.Emit(this,StreetSignals.Kind.Shot,transform.position);
                    LaunchProjectile(plasma,emission,plasmaAxis);
                    // Rejected input and interrupted clips do not consume a turn.
                    rightNext=plasma;
                }
                nextAttack=Mathf.Max(nextAttack,Time.time+.35f);
                break;
            }
            yield return null;
        }
        ClearCharge();
        attack=null;
    }

    private void HitNearby()
    {
        Vector3 origin = GetComponent<CharacterController>().bounds.center;
        Vector3 center = origin + transform.forward * 1.65f;
        var hit = new HashSet<IEyeBeamDamageReceiver>();
        foreach (Collider target in Physics.OverlapSphere(center, 1.35f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (target.transform.IsChildOf(transform)) continue;
            var receiver = target.GetComponentInParent<IEyeBeamDamageReceiver>();
            if (receiver != null && hit.Add(receiver))
                receiver.TakeBeamDamage(UpgradeManager.HasArmor(Armor.LeftArmWar) && warDeployed ? 120f : 45f, target.ClosestPoint(center), transform.forward);
        }
    }

    private void LaunchProjectile(bool plasma, Vector3? emission, Vector3? plasmaAxis)
    {
        var hand = animator.GetBoneTransform(plasma ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
        Vector3 origin = emission ?? (hand ? hand.position : GetComponent<CharacterController>().bounds.center);
        if (plasma && plasmaAxis.HasValue)
        {
            releaseDirection = plasmaAxis.Value;
            followThrough = Time.time + .45f;
            GiantProjectile.Spawn(transform, origin, releaseDirection, true);
            return;
        }
        Vector3 direction = Camera.main ? Camera.main.transform.forward : transform.forward;
        if (Camera.main)
        {
            Ray aim = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f));
            // Keep the focus plane in front of the actor even at maximum orbit zoom.
            float cameraDepth=Mathf.Max(0,Vector3.Dot(origin-aim.origin,aim.direction));
            float distance=cameraDepth+50f;
            Vector3 point=aim.GetPoint(distance);
            foreach (var hit in Physics.RaycastAll(aim, distance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.distance <= cameraDepth || hit.distance >= distance) continue;
                distance = hit.distance;
                point = hit.point;
            }
            direction = (point - origin).normalized;
        }
        GiantProjectile.Spawn(transform, origin + direction * 0.12f, direction, plasma);
    }
}
