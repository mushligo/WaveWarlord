using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace WaveWarlord.EditorTools
{
    /// <summary>
    /// R2 外围装配工具：将海盗船长人形模型挂为 Captain 的 Visual 子节点并对齐碰撞体脚底，
    /// 同时生成基础 AnimatorController（1D Locomotion 混合树 + 空中状态 + UpperBody 分层遮罩）。
    /// </summary>
    public static class R2CaptainVisualSetup
    {
        private const string AnimOutputDir = "Assets/_Game/Animations";
        private const string MaskAssetPath = AnimOutputDir + "/UpperBodyMask.mask";
        private const string ControllerAssetPath = AnimOutputDir + "/CaptainAnimator.controller";

        private const string CaptainPrefabPath =
            "Assets/PolygonPirates/Prefabs/Characters/FixedScaleCharacter/Character_Pirate_Captain_01_FixedScale.prefab";

        private const string MaleAnimRoot = "Assets/Kevin Iglesias/Human Animations/Animations/Male";
        private const string IdleFbx = MaleAnimRoot + "/Idles/HumanM@Idle01.fbx";
        private const string WalkFbx = MaleAnimRoot + "/Movement/Walk/HumanM@Walk01_Forward.fbx";
        private const string RunFbx = MaleAnimRoot + "/Movement/Run/HumanM@Run01_Forward.fbx";
        private const string FallFbx = MaleAnimRoot + "/Movement/Jump/HumanM@Fall01.fbx";
        private const string LandFbx = MaleAnimRoot + "/Movement/Jump/HumanM@Jump01 - Land.fbx";
        private const string InteractFbx = MaleAnimRoot + "/Social/Conversation/HumanM@HandWave01.fbx";
        private const string AttackFbx = MaleAnimRoot + "/Combat/1H/HumanM@Attack1H01_R.fbx";

        [MenuItem("WaveWarlord/R2/Setup Captain Visual & Animator")]
        public static void SetupCaptainVisualAndAnimator()
        {
            Directory.CreateDirectory(AnimOutputDir);

            AvatarMask upperBodyMask = CreateOrUpdateUpperBodyMask();
            AnimatorController controller = CreateOrUpdateAnimatorController(upperBodyMask);
            MountCaptainVisualInActiveScene(controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[R2Setup] 海盗船长 Visual 挂载与 CaptainAnimator.controller 生成完成，请按 Ctrl+S 保存场景。");
        }

        private static AvatarMask CreateOrUpdateUpperBodyMask()
        {
            AvatarMask mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskAssetPath);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, MaskAssetPath);
            }

            // 仅启用躯干、头部与双臂，屏蔽根位移与双腿，确保跑动时上半身独立播交互/攻击动作。
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFootIK, false);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFootIK, false);

            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Body, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Head, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightArm, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightFingers, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftHandIK, true);
            mask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightHandIK, true);

            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static AnimatorController CreateOrUpdateAnimatorController(AvatarMask upperBodyMask)
        {
            if (File.Exists(ControllerAssetPath))
            {
                AssetDatabase.DeleteAsset(ControllerAssetPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerAssetPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Interact", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            // 默认接地，避免开局第一帧误入 Fall 状态。
            AnimatorControllerParameter[] parameters = controller.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].name == "IsGrounded")
                {
                    parameters[i].defaultBool = true;
                }
            }
            controller.parameters = parameters;

            AnimationClip idleClip = LoadClip(IdleFbx);
            AnimationClip walkClip = LoadClip(WalkFbx);
            AnimationClip runClip = LoadClip(RunFbx);
            AnimationClip fallClip = LoadClip(FallFbx);
            AnimationClip landClip = LoadClip(LandFbx);
            AnimationClip interactClip = LoadClip(InteractFbx);
            AnimationClip attackClip = LoadClip(AttackFbx);

            // Layer 0: Base Layer（1D Locomotion 混合树 + Fall/Land）
            AnimatorStateMachine baseSm = controller.layers[0].stateMachine;
            AnimatorState locomotionState = controller.CreateBlendTreeInController("Locomotion", out BlendTree blendTree, 0);
            blendTree.blendType = BlendTreeType.Simple1D;
            blendTree.blendParameter = "Speed";
            blendTree.useAutomaticThresholds = false;
            if (idleClip != null) blendTree.AddChild(idleClip, 0f);
            if (walkClip != null) blendTree.AddChild(walkClip, 0.5f);
            if (runClip != null) blendTree.AddChild(runClip, 1f);
            baseSm.defaultState = locomotionState;

            AnimatorState fallState = baseSm.AddState("Fall", new Vector3(300f, 120f, 0f));
            fallState.motion = fallClip;

            AnimatorState landState = baseSm.AddState("Land", new Vector3(300f, 220f, 0f));
            landState.motion = landClip;

            AnimatorStateTransition toFall = locomotionState.AddTransition(fallState);
            toFall.hasExitTime = false;
            toFall.duration = 0.1f;
            toFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

            AnimatorStateTransition toLand = fallState.AddTransition(landState);
            toLand.hasExitTime = false;
            toLand.duration = 0.05f;
            toLand.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            AnimatorStateTransition landToLocomotion = landState.AddTransition(locomotionState);
            landToLocomotion.hasExitTime = true;
            landToLocomotion.exitTime = 0.7f;
            landToLocomotion.duration = 0.15f;

            // Layer 1: UpperBody 分层遮罩（默认 Empty 不覆盖骨骼；Interact / Attack 播完自动回 Empty）
            AnimatorControllerLayer upperLayer = new AnimatorControllerLayer
            {
                name = "UpperBody",
                avatarMask = upperBodyMask,
                blendingMode = AnimatorLayerBlendingMode.Override,
                defaultWeight = 1f,
                stateMachine = new AnimatorStateMachine
                {
                    name = "UpperBody",
                    hideFlags = HideFlags.HideInHierarchy
                }
            };
            AssetDatabase.AddObjectToAsset(upperLayer.stateMachine, controller);
            controller.AddLayer(upperLayer);

            AnimatorStateMachine upperSm = upperLayer.stateMachine;
            AnimatorState emptyState = upperSm.AddState("Empty", new Vector3(240f, 40f, 0f));
            upperSm.defaultState = emptyState;

            AnimatorState interactState = upperSm.AddState("Interact", new Vector3(480f, 0f, 0f));
            interactState.motion = interactClip;

            AnimatorState attackState = upperSm.AddState("Attack", new Vector3(480f, 100f, 0f));
            attackState.motion = attackClip;

            AnimatorStateTransition toInteract = emptyState.AddTransition(interactState);
            toInteract.hasExitTime = false;
            toInteract.duration = 0.1f;
            toInteract.AddCondition(AnimatorConditionMode.If, 0f, "Interact");

            AnimatorStateTransition interactDone = interactState.AddTransition(emptyState);
            interactDone.hasExitTime = true;
            interactDone.exitTime = 0.85f;
            interactDone.duration = 0.15f;

            AnimatorStateTransition toAttack = emptyState.AddTransition(attackState);
            toAttack.hasExitTime = false;
            toAttack.duration = 0.05f;
            toAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            AnimatorStateTransition attackDone = attackState.AddTransition(emptyState);
            attackDone.hasExitTime = true;
            attackDone.exitTime = 0.85f;
            attackDone.duration = 0.12f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static void MountCaptainVisualInActiveScene(AnimatorController controller)
        {
            GameObject captain = GameObject.Find("Captain");
            if (captain == null)
            {
                Debug.LogWarning("[R2Setup] 当前场景未找到 Captain 物体，请先打开 HarborLab.unity 再执行菜单。");
                return;
            }

            Undo.RegisterFullObjectHierarchyUndo(captain, "Setup Captain Visual");

            // 隐藏原胶囊占位网格，保留根物体逻辑脚本与 CharacterController。
            MeshRenderer rootMesh = captain.GetComponent<MeshRenderer>();
            if (rootMesh != null)
            {
                rootMesh.enabled = false;
            }

            // 对齐人形脚底：Pivot 在脚底 Y=0，碰撞体中心抬至身高一半。
            CharacterController cc = captain.GetComponent<CharacterController>();
            if (cc != null)
            {
                cc.height = 1.8f;
                cc.radius = 0.35f;
                cc.center = new Vector3(0f, 0.9f, 0f);
            }

            Vector3 pos = captain.transform.position;
            captain.transform.position = new Vector3(pos.x, 0f, pos.z);

            Transform existingVisual = captain.transform.Find("Visual");
            if (existingVisual != null)
            {
                Undo.DestroyObjectImmediate(existingVisual.gameObject);
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CaptainPrefabPath);
            if (prefab == null)
            {
                Debug.LogError($"[R2Setup] 找不到海盗船长预制体：{CaptainPrefabPath}");
                return;
            }

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, captain.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;

            Animator animator = visual.GetComponent<Animator>();
            if (animator == null)
            {
                animator = visual.AddComponent<Animator>();
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;

            EditorSceneManager.MarkSceneDirty(captain.scene);
        }

        private static AnimationClip LoadClip(string fbxPath)
        {
            AnimationClip clip = AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

            if (clip == null)
            {
                Debug.LogWarning($"[R2Setup] 未在 {fbxPath} 找到动画片段，请检查路径。");
            }
            return clip;
        }
    }
}
