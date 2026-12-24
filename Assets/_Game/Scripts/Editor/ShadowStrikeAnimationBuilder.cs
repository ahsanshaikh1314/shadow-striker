using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShadowStrike.Editor
{
    public enum BlinkCharacterRole
    {
        Player,
        Sentinel,
        Gunner,
        BossSentinel,
        BossGunner
    }

    /// <summary>
    /// Builds URP character materials, custom Animator Controllers from the Blink Starter Pack,
    /// and role-differentiated low-poly character models with weapons and accessories.
    /// </summary>
    [InitializeOnLoad]
    public static class ShadowStrikeAnimationBuilder
    {
        public const string AnimationsRoot = "Assets/_Game/Animations";

        private const string BlinkPrefabPath = "Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/Prefabs_Humans/HumanMale_Character_FREE.prefab";
        private const string BlinkModelPath = "Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/Meshes_Humans/HumanMale_Character.fbx";
        private const string BlinkArmorTexPath = "Assets/Blink/Art/Characters/LowPoly/FREE_HumanLowPoly/Textures_Humans/LowPolyArmorTexture.png";
        private const string BlinkAnimRoot = "Assets/Blink/Art/Animations/Animations_Starter_Pack";

        private struct MaterialSet
        {
            public Material Body;
            public Material Hair;
            public Material Eyes;
            public Material Underwear;
            public Material Armor;
            public Material Accent;
            public Material Steel;
        }

        static ShadowStrikeAnimationBuilder()
        {
            EditorApplication.delayCall += EnsureBuiltOnce;
        }

        private static void EnsureBuiltOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            if (!CanBuildBlinkCharacters())
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimationsRoot}/PlayerAnimator.controller") == null)
            {
                RebuildAllAnimatedCharacters();
            }
        }

        [MenuItem("Shadow Strike/5. Rebuild Animated Characters & Controllers", false, 24)]
        public static void RebuildAllAnimatedCharacters()
        {
            if (!CanBuildBlinkCharacters())
            {
                Debug.LogWarning("[Shadow Strike] Blink character prefab not found; skipping animated character build.");
                return;
            }

            ShadowStrikeAssetBuilder.BuildAllAssetsAndPrefabs();
            Debug.Log("[Shadow Strike] Rebuilt URP Blink materials, Animator Controllers, and animated character prefabs.");
        }

        public static bool CanBuildBlinkCharacters()
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(BlinkPrefabPath) != null;
        }

        public static void EnsureAllControllersAndMaterials()
        {
            EnsureFolder("Assets/_Game");
            EnsureFolder(AnimationsRoot);
            EnsureFolder(ShadowStrikeAssetBuilder.MaterialsRoot);

            BuildPlayerController();
            BuildSentinelController();
            BuildGunnerController();
            BuildBossController();
        }

        public static Animator AttachBlinkCharacter(Transform visualRoot, BlinkCharacterRole role, Material sharedPaletteMat)
        {
            GameObject blinkPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BlinkPrefabPath);
            if (blinkPrefab == null)
            {
                return null;
            }

            EnsureAllControllersAndMaterials();

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(blinkPrefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "CharacterModel";
            instance.transform.SetParent(visualRoot, false);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            MaterialSet mats = GetOrCreateRoleMaterials(role);
            ApplyUrpMaterials(instance, mats);
            ConfigureArmorAndAppearance(instance.transform, role);
            AttachRoleAccessories(instance.transform, role, mats);

            Animator animator = instance.GetComponent<Animator>();
            if (animator == null)
            {
                animator = instance.AddComponent<Animator>();
            }

            Avatar avatar = FindHumanAvatar();
            if (avatar != null)
            {
                animator.avatar = avatar;
            }

            animator.runtimeAnimatorController = GetControllerForRole(role);
            animator.applyRootMotion = false;
            // Off-screen guards keep their state but skip posing the skeleton.
            animator.cullingMode = role == BlinkCharacterRole.Player
                ? AnimatorCullingMode.AlwaysAnimate
                : AnimatorCullingMode.CullUpdateTransforms;
            animator.updateMode = AnimatorUpdateMode.Normal;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].shadowCastingMode = ShadowCastingMode.Off;
                renderers[i].receiveShadows = false;
            }

            return animator;
        }

        private static RuntimeAnimatorController GetControllerForRole(BlinkCharacterRole role)
        {
            string controllerName = role switch
            {
                BlinkCharacterRole.Player => "PlayerAnimator.controller",
                BlinkCharacterRole.Sentinel => "SentinelAnimator.controller",
                BlinkCharacterRole.Gunner => "GunnerAnimator.controller",
                BlinkCharacterRole.BossSentinel => "BossAnimator.controller",
                BlinkCharacterRole.BossGunner => "BossAnimator.controller",
                _ => "PlayerAnimator.controller"
            };

            return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimationsRoot}/{controllerName}");
        }

        private static Avatar FindHumanAvatar()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(BlinkModelPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Avatar avatar)
                {
                    return avatar;
                }
            }
            return null;
        }

        private static AnimationClip LoadBlinkClip(string relativeFbxPath, string clipName)
        {
            string fullPath = $"{BlinkAnimRoot}/{relativeFbxPath}";
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(fullPath);
            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__") && clip.name == clipName)
                {
                    return clip;
                }
            }

            for (int i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && !clip.name.StartsWith("__preview__") && clip.name != "tpose")
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[Shadow Strike] Missing Blink clip '{clipName}' at {fullPath}");
            return null;
        }

        private static AnimatorController CreateController(string fileName)
        {
            string path = $"{AnimationsRoot}/{fileName}";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null)
            {
                AssetDatabase.DeleteAsset(path);
            }
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        private static void BuildPlayerController()
        {
            AnimatorController controller = CreateController("PlayerAnimator.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsHidden", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("AttackIndex", AnimatorControllerParameterType.Int);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Caught", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Victory", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // 1. Locomotion Blend Tree: IdleCombat -> RunForward -> Sprint
            AnimatorState locomotion = controller.CreateBlendTreeInController("Locomotion", out BlendTree locoTree, 0);
            locoTree.blendParameter = "Speed";
            locoTree.blendType = BlendTreeType.Simple1D;
            locoTree.AddChild(LoadBlinkClip("Combat/IdleCombat.fbx", "IdleCombat"), 0f);
            locoTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 0.45f);
            locoTree.AddChild(LoadBlinkClip("Movement/Sprint.fbx", "Sprint"), 1.0f);
            sm.defaultState = locomotion;

            // 2. Stealth Hiding Blend Tree: BlockingLoop (crouched guard) -> RunForward (stealth creep)
            AnimatorState stealth = controller.CreateBlendTreeInController("StealthCover", out BlendTree stealthTree, 0);
            stealthTree.blendParameter = "Speed";
            stealthTree.blendType = BlendTreeType.Simple1D;
            stealthTree.AddChild(LoadBlinkClip("Combat/BlockingLoop.fbx", "BlockingLoop"), 0f);
            stealthTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 1.0f);
            stealth.speed = 0.8f;

            AddBoolTransition(locomotion, stealth, "IsHidden", true, 0.1f);
            AddBoolTransition(stealth, locomotion, "IsHidden", false, 0.1f);

            // 3. Three rotating Assassination Finishers (1H Slash, 2H Spin Cleave, Shadow Roll Strike)
            AnimatorState atkSlash = sm.AddState("Assassinate_Slash");
            atkSlash.motion = LoadBlinkClip("Combat/MeleeAttack_OneHanded.fbx", "MeleeAttack_OneHanded");
            atkSlash.speed = 1.75f;

            AnimatorState atkSpin = sm.AddState("Assassinate_Spin");
            atkSpin.motion = LoadBlinkClip("Combat/MeleeAttack_TwoHanded.fbx", "MeleeAttack_TwoHanded");
            atkSpin.speed = 2.3f;

            AnimatorState atkRoll = sm.AddState("Assassinate_Roll");
            atkRoll.motion = LoadBlinkClip("Movement/RollForward.fbx", "RollForward");
            atkRoll.speed = 1.95f;

            AddAttackVariant(sm, atkSlash, 0);
            AddAttackVariant(sm, atkSpin, 1);
            AddAttackVariant(sm, atkRoll, 2);

            AddExitTransition(atkSlash, locomotion, 0.82f, 0.1f);
            AddExitTransition(atkSpin, locomotion, 0.78f, 0.12f);
            AddExitTransition(atkRoll, locomotion, 0.85f, 0.1f);
            AddMoveInterrupt(atkSlash, locomotion, 0.35f);
            AddMoveInterrupt(atkSpin, locomotion, 0.25f);
            AddMoveInterrupt(atkRoll, locomotion, 0.45f);

            // 4. Hit Stagger
            AnimatorState getHit = sm.AddState("GetHit");
            getHit.motion = LoadBlinkClip("Combat/GetHit.fbx", "GetHit");
            getHit.speed = 1.55f;

            AnimatorStateTransition hitTr = sm.AddAnyStateTransition(getHit);
            hitTr.canTransitionToSelf = false;
            hitTr.hasExitTime = false;
            hitTr.duration = 0.05f;
            hitTr.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            hitTr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            hitTr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Caught");
            hitTr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Victory");
            AddExitTransition(getHit, locomotion, 0.85f, 0.1f);
            AddMoveInterrupt(getHit, locomotion, 0.3f);

            // 5. Caught by Sentinel (StunnedLoop), Death, and Level Victory (Buff)
            AnimatorState caught = sm.AddState("Caught");
            caught.motion = LoadBlinkClip("Combat/StunnedLoop.fbx", "StunnedLoop");
            AddAnyStateBool(sm, caught, "Caught", true, 0.08f);

            AnimatorState death = sm.AddState("Death");
            death.motion = LoadBlinkClip("Combat/Death.fbx", "Death");
            AddAnyStateBool(sm, death, "Dead", true, 0.08f);

            AnimatorState victory = sm.AddState("Victory");
            victory.motion = LoadBlinkClip("Combat/Buff.fbx", "Buff");
            AddAnyStateBool(sm, victory, "Victory", true, 0.12f);

            EditorUtility.SetDirty(controller);
        }

        private static void BuildSentinelController()
        {
            AnimatorController controller = CreateController("SentinelAnimator.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsSuspicious", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Alert", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState patrol = controller.CreateBlendTreeInController("Patrol", out BlendTree patrolTree, 0);
            patrolTree.blendParameter = "Speed";
            patrolTree.blendType = BlendTreeType.Simple1D;
            patrolTree.AddChild(LoadBlinkClip("Movement/Idle.fbx", "Idle"), 0f);
            patrolTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 1f);
            patrol.speed = 0.78f;
            sm.defaultState = patrol;

            AnimatorState suspicious = controller.CreateBlendTreeInController("Suspicious", out BlendTree suspTree, 0);
            suspTree.blendParameter = "Speed";
            suspTree.blendType = BlendTreeType.Simple1D;
            suspTree.AddChild(LoadBlinkClip("Combat/IdleCombat.fbx", "IdleCombat"), 0f);
            suspTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 1f);
            suspicious.speed = 0.92f;

            AddBoolTransition(patrol, suspicious, "IsSuspicious", true, 0.1f);
            AddBoolTransition(suspicious, patrol, "IsSuspicious", false, 0.15f);

            AnimatorState alertShout = sm.AddState("AlertShout");
            alertShout.motion = LoadBlinkClip("Combat/Buff.fbx", "Buff");
            alertShout.speed = 1.35f;
            AddAnyStateTrigger(sm, alertShout, "Alert", 0.06f);
            AddExitTransition(alertShout, suspicious, 0.7f, 0.12f);
            AddMoveInterrupt(alertShout, suspicious, 0.3f);
            AddStrike(controller, sm, suspicious);

            AddGuardHitAndDeath(sm, patrol);
            EditorUtility.SetDirty(controller);
        }

        private static void BuildGunnerController()
        {
            AnimatorController controller = CreateController("GunnerAnimator.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState patrol = controller.CreateBlendTreeInController("Patrol", out BlendTree patrolTree, 0);
            patrolTree.blendParameter = "Speed";
            patrolTree.blendType = BlendTreeType.Simple1D;
            patrolTree.AddChild(LoadBlinkClip("Movement/Idle.fbx", "Idle"), 0f);
            patrolTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 1f);
            patrol.speed = 0.82f;
            sm.defaultState = patrol;

            AnimatorState aimReady = sm.AddState("AimReady");
            aimReady.motion = LoadBlinkClip("Combat/IdleCombat.fbx", "IdleCombat");

            AnimatorState fireShot = sm.AddState("FireShot");
            fireShot.motion = LoadBlinkClip("Combat/BowShot.fbx", "BowShot");
            fireShot.speed = 1.55f;

            AddBoolTransition(patrol, aimReady, "IsAttacking", true, 0.08f);
            AddBoolTransition(aimReady, patrol, "IsAttacking", false, 0.12f);

            AddAnyStateTrigger(sm, fireShot, "Fire", 0.04f);
            AddExitTransition(fireShot, aimReady, 0.85f, 0.08f);
            AddMoveInterrupt(fireShot, patrol, 0.2f);
            AddStrike(controller, sm, patrol);

            AddGuardHitAndDeath(sm, patrol);
            EditorUtility.SetDirty(controller);
        }

        private static void BuildBossController()
        {
            AnimatorController controller = CreateController("BossAnimator.controller");
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsSuspicious", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsAttacking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Fire", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Alert", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Dead", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState patrol = controller.CreateBlendTreeInController("BossPatrol", out BlendTree patrolTree, 0);
            patrolTree.blendParameter = "Speed";
            patrolTree.blendType = BlendTreeType.Simple1D;
            patrolTree.AddChild(LoadBlinkClip("Combat/IdleCombat.fbx", "IdleCombat"), 0f);
            patrolTree.AddChild(LoadBlinkClip("Movement/RunForward.fbx", "RunForward"), 1f);
            patrol.speed = 0.68f;
            sm.defaultState = patrol;

            AnimatorState combatStance = sm.AddState("BossStance");
            combatStance.motion = LoadBlinkClip("Combat/BlockingLoop.fbx", "BlockingLoop");

            AnimatorState bossFire = sm.AddState("BossCastFire");
            bossFire.motion = LoadBlinkClip("Combat/SpellCast.fbx", "SpellCast");
            bossFire.speed = 1.5f;

            AnimatorState bossAlert = sm.AddState("BossAlert");
            bossAlert.motion = LoadBlinkClip("Combat/Buff.fbx", "Buff");
            bossAlert.speed = 1.3f;

            AddBoolTransition(patrol, combatStance, "IsAttacking", true, 0.08f);
            AddBoolTransition(patrol, combatStance, "IsSuspicious", true, 0.1f);
            // Only stand in the stance while standing, or a running boss would flicker between the two.
            foreach (AnimatorStateTransition enter in patrol.transitions)
            {
                enter.AddCondition(AnimatorConditionMode.Less, 0.5f, "Speed");
            }

            AnimatorStateTransition backToPatrol = combatStance.AddTransition(patrol);
            backToPatrol.hasExitTime = false;
            backToPatrol.duration = 0.14f;
            backToPatrol.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsAttacking");
            backToPatrol.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsSuspicious");

            AddAnyStateTrigger(sm, bossFire, "Fire", 0.05f);
            AddExitTransition(bossFire, combatStance, 0.8f, 0.1f);

            AddAnyStateTrigger(sm, bossAlert, "Alert", 0.06f);
            AddExitTransition(bossAlert, combatStance, 0.7f, 0.12f);
            AddMoveInterrupt(bossAlert, patrol, 0.3f);
            AddMoveInterrupt(bossFire, patrol, 0.2f);
            AddMoveInterrupt(combatStance, patrol, 0f);
            AddStrike(controller, sm, patrol);

            AddGuardHitAndDeath(sm, patrol, deathSpeed: 0.85f);
            EditorUtility.SetDirty(controller);
        }

        private static void AddGuardHitAndDeath(AnimatorStateMachine sm, AnimatorState returnState, float deathSpeed = 1.0f)
        {
            AnimatorState hitState = sm.AddState("GetHit");
            hitState.motion = LoadBlinkClip("Combat/GetHit.fbx", "GetHit");
            hitState.speed = 1.4f;
            AddAnyStateTrigger(sm, hitState, "Hit", 0.04f);
            AddExitTransition(hitState, returnState, 0.88f, 0.1f);
            AddMoveInterrupt(hitState, returnState, 0.3f);

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = LoadBlinkClip("Combat/Death.fbx", "Death");
            deathState.speed = deathSpeed;
            AddAnyStateTrigger(sm, deathState, "Dead", 0.06f);
        }

        // Once the body is moving, the legs must run: leave the pose after this much of it.
        private static void AddMoveInterrupt(AnimatorState from, AnimatorState to, float earliest)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = earliest > 0f;
            tr.exitTime = earliest;
            tr.duration = 0.1f;
            tr.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Speed");
        }

        // A melee blow: the Warden's halberd and the Ninja's dash.
        private static void AddStrike(AnimatorController controller, AnimatorStateMachine sm, AnimatorState returnState)
        {
            controller.AddParameter("Strike", AnimatorControllerParameterType.Trigger);
            AnimatorState strike = sm.AddState("Strike");
            strike.motion = LoadBlinkClip("Combat/MeleeAttack_OneHanded.fbx", "MeleeAttack_OneHanded");
            strike.speed = 1.2f;
            AddAnyStateTrigger(sm, strike, "Strike", 0.05f);
            AddExitTransition(strike, returnState, 0.85f, 0.1f);
        }

        private static void AddAttackVariant(AnimatorStateMachine sm, AnimatorState targetState, int index)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(targetState);
            tr.canTransitionToSelf = false;
            tr.hasExitTime = false;
            tr.duration = 0.04f;
            tr.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            tr.AddCondition(AnimatorConditionMode.Equals, index, "AttackIndex");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Dead");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Caught");
            tr.AddCondition(AnimatorConditionMode.IfNot, 0f, "Victory");
        }

        private static void AddBoolTransition(AnimatorState from, AnimatorState to, string param, bool value, float duration)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }

        private static void AddAnyStateBool(AnimatorStateMachine sm, AnimatorState to, string param, bool value, float duration)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.canTransitionToSelf = false;
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, param);
        }

        private static void AddAnyStateTrigger(AnimatorStateMachine sm, AnimatorState to, string triggerParam, float duration)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(to);
            tr.canTransitionToSelf = false;
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.AddCondition(AnimatorConditionMode.If, 0f, triggerParam);
        }

        private static void AddExitTransition(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            AnimatorStateTransition tr = from.AddTransition(to);
            tr.hasExitTime = true;
            tr.exitTime = exitTime;
            tr.duration = duration;
        }

        private static MaterialSet GetOrCreateRoleMaterials(BlinkCharacterRole role)
        {
            Texture2D armorTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BlinkArmorTexPath);

            Material bodyMat = CreateOrUpdateUrpLit("Mat_Blink_Body_URP.mat", null, Hex("#C79274"), 0.08f, 0f);
            Material hairMat = CreateOrUpdateUrpLit("Mat_Blink_Hair_URP.mat", null, Hex("#211D2C"), 0.1f, 0f);
            Material eyesMat = CreateOrUpdateUrpLit("Mat_Blink_Eyes_URP.mat", null, Hex("#0A0C10"), 0.3f, 0f);
            Material underwearMat = CreateOrUpdateUrpLit("Mat_Blink_Underwear_URP.mat", null, Hex("#242936"), 0.1f, 0f);
            Material steelMat = CreateOrUpdateUrpLit("Mat_Blink_Steel_URP.mat", null, Hex("#C4CDD9"), 0.55f, 0.7f);

            (string armorMatName, Color armorTint, float smoothness, float metallic, string accentName, Color accentColor) = role switch
            {
                BlinkCharacterRole.Player => ("Mat_Blink_PlayerArmor_URP.mat", Hex("#3C4A6B"), 0.2f, 0.1f, "Mat_Blink_PlayerAccent_URP.mat", Hex("#D93845")),
                BlinkCharacterRole.Sentinel => ("Mat_Blink_SentinelArmor_URP.mat", Hex("#E8B938"), 0.35f, 0.35f, "Mat_Blink_SentinelAccent_URP.mat", Hex("#F2C94C")),
                BlinkCharacterRole.Gunner => ("Mat_Blink_GunnerArmor_URP.mat", Hex("#D14952"), 0.28f, 0.25f, "Mat_Blink_GunnerAccent_URP.mat", Hex("#FF5938")),
                BlinkCharacterRole.BossSentinel => ("Mat_Blink_BossSentinelArmor_URP.mat", Hex("#F2C94C"), 0.45f, 0.45f, "Mat_Blink_BossAccent_URP.mat", Hex("#FF3B3B")),
                BlinkCharacterRole.BossGunner => ("Mat_Blink_BossGunnerArmor_URP.mat", Hex("#B83B48"), 0.42f, 0.4f, "Mat_Blink_BossAccent_URP.mat", Hex("#F2C94C")),
                _ => ("Mat_Blink_PlayerArmor_URP.mat", Color.white, 0.2f, 0.1f, "Mat_Blink_PlayerAccent_URP.mat", Color.red)
            };

            Material armorMat = CreateOrUpdateUrpLit(armorMatName, armorTex, armorTint, smoothness, metallic);
            Material accentMat = CreateOrUpdateUrpLit(accentName, null, accentColor, 0.25f, 0.2f);

            return new MaterialSet
            {
                Body = bodyMat,
                Hair = hairMat,
                Eyes = eyesMat,
                Underwear = underwearMat,
                Armor = armorMat,
                Accent = accentMat,
                Steel = steelMat
            };
        }

        private static Material CreateOrUpdateUrpLit(string fileName, Texture2D baseTex, Color baseColor, float smoothness, float metallic)
        {
            string path = $"{ShadowStrikeAssetBuilder.MaterialsRoot}/{fileName}";
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = litShader;
            }

            mat.SetTexture("_BaseMap", baseTex);
            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetColor("_EmissionColor", Color.black);
            mat.EnableKeyword("_EMISSION");
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyUrpMaterials(GameObject characterRoot, MaterialSet mats)
        {
            SkinnedMeshRenderer[] renderers = characterRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SkinnedMeshRenderer smr = renderers[i];
                Material[] sharedMats = smr.sharedMaterials;
                for (int m = 0; m < sharedMats.Length; m++)
                {
                    string matName = sharedMats[m] != null ? sharedMats[m].name : string.Empty;
                    sharedMats[m] = matName switch
                    {
                        "Body" => mats.Body,
                        "Hair" => mats.Hair,
                        "Eyes" => mats.Eyes,
                        "Underwear" => mats.Underwear,
                        _ => mats.Armor
                    };
                }
                smr.sharedMaterials = sharedMats;
            }
        }

        private static void ConfigureArmorAndAppearance(Transform root, BlinkCharacterRole role)
        {
            // Reset all toggleable pieces first
            SetChildActive(root, "Starter_Chest", false);
            SetChildActive(root, "Starter_Pants", false);
            SetChildActive(root, "Starter_Boots", false);

            SetChildActive(root, "PlateSet1_Helmet", false);
            SetChildActive(root, "PlateSet1_Chest", false);
            SetChildActive(root, "PlateSet1_Shoulders", false);
            SetChildActive(root, "PlateSet1_Gloves", false);
            SetChildActive(root, "PlateSet1_Pants", false);
            SetChildActive(root, "PlateSet1_Boots", false);

            SetChildActive(root, "Hair7", false);
            SetChildActive(root, "Beard6", false);
            SetChildActive(root, "Moustache4", false);

            switch (role)
            {
                case BlinkCharacterRole.Player:
                    SetChildActive(root, "Starter_Chest", true);
                    SetChildActive(root, "Starter_Pants", true);
                    SetChildActive(root, "Starter_Boots", true);
                    SetChildActive(root, "PlateSet1_Gloves", true);
                    SetChildActive(root, "Hair7", true);
                    break;

                case BlinkCharacterRole.Sentinel:
                    SetChildActive(root, "PlateSet1_Helmet", true);
                    SetChildActive(root, "PlateSet1_Chest", true);
                    SetChildActive(root, "PlateSet1_Gloves", true);
                    SetChildActive(root, "PlateSet1_Pants", true);
                    SetChildActive(root, "PlateSet1_Boots", true);
                    break;

                case BlinkCharacterRole.Gunner:
                    SetChildActive(root, "Starter_Chest", true);
                    SetChildActive(root, "PlateSet1_Shoulders", true);
                    SetChildActive(root, "PlateSet1_Gloves", true);
                    SetChildActive(root, "PlateSet1_Pants", true);
                    SetChildActive(root, "PlateSet1_Boots", true);
                    SetChildActive(root, "Hair7", true);
                    SetChildActive(root, "Beard6", true);
                    SetChildActive(root, "Moustache4", true);
                    break;

                case BlinkCharacterRole.BossSentinel:
                case BlinkCharacterRole.BossGunner:
                    SetChildActive(root, "PlateSet1_Helmet", true);
                    SetChildActive(root, "PlateSet1_Chest", true);
                    SetChildActive(root, "PlateSet1_Shoulders", true);
                    SetChildActive(root, "PlateSet1_Gloves", true);
                    SetChildActive(root, "PlateSet1_Pants", true);
                    SetChildActive(root, "PlateSet1_Boots", true);
                    break;
            }
        }

        private static void AttachRoleAccessories(Transform root, BlinkCharacterRole role, MaterialSet mats)
        {
            Transform rightHand = FindDeepChild(root, "jointItemR");
            Transform leftHand = FindDeepChild(root, "jointItemL");
            Transform headBone = FindDeepChild(root, "Head_M");
            Transform spineBone = FindDeepChild(root, "Spine2_M");

            switch (role)
            {
                case BlinkCharacterRole.Player:
                    if (rightHand != null)
                    {
                        BuildKatana(rightHand, mats.Steel, mats.Accent, lengthScale: 1.0f);
                    }
                    if (leftHand != null)
                    {
                        BuildKatana(leftHand, mats.Steel, mats.Accent, lengthScale: 0.62f);
                    }
                    if (headBone != null)
                    {
                        AttachWorldAlignedPart("NinjaMask", headBone, PrimitiveType.Cube, mats.Underwear,
                            headBone.position + new Vector3(0f, 0.08f, 0.02f), new Vector3(0.24f, 0.13f, 0.23f));
                        AttachWorldAlignedPart("NinjaHeadband", headBone, PrimitiveType.Cube, mats.Accent,
                            headBone.position + new Vector3(0f, 0.21f, 0f), new Vector3(0.26f, 0.06f, 0.26f));
                    }
                    if (spineBone != null)
                    {
                        AttachWorldAlignedPart("ScarfTail", spineBone, PrimitiveType.Cube, mats.Accent,
                            spineBone.position + new Vector3(0f, 0.09f, -0.22f), new Vector3(0.16f, 0.06f, 0.44f),
                            Quaternion.Euler(18f, 0f, 0f));
                    }
                    break;

                case BlinkCharacterRole.Sentinel:
                    if (rightHand != null)
                    {
                        BuildSentinelHalberd(rightHand, mats.Steel, mats.Accent);
                    }
                    break;

                case BlinkCharacterRole.Gunner:
                    if (rightHand != null)
                    {
                        BuildCrossbowRifle(rightHand, mats.Steel, mats.Accent);
                    }
                    break;

                case BlinkCharacterRole.BossSentinel:
                case BlinkCharacterRole.BossGunner:
                    if (rightHand != null)
                    {
                        BuildBossGreatsword(rightHand, mats.Steel, mats.Accent);
                    }
                    if (headBone != null)
                    {
                        AttachWorldAlignedPart("BossCrown", headBone, PrimitiveType.Cube, mats.Accent,
                            headBone.position + new Vector3(0f, 0.34f, 0f), new Vector3(0.28f, 0.14f, 0.28f));
                        AttachWorldAlignedPart("BossHornL", headBone, PrimitiveType.Cube, mats.Accent,
                            headBone.position + new Vector3(-0.18f, 0.35f, 0.05f), new Vector3(0.06f, 0.22f, 0.06f),
                            Quaternion.Euler(15f, 0f, 25f));
                        AttachWorldAlignedPart("BossHornR", headBone, PrimitiveType.Cube, mats.Accent,
                            headBone.position + new Vector3(0.18f, 0.35f, 0.05f), new Vector3(0.06f, 0.22f, 0.06f),
                            Quaternion.Euler(15f, 0f, -25f));
                    }
                    break;
            }
        }

        private static void BuildKatana(Transform handJoint, Material bladeMat, Material hiltMat, float lengthScale)
        {
            GameObject weapon = new GameObject("Katana");
            weapon.transform.SetParent(handJoint, false);
            weapon.transform.localPosition = Vector3.zero;
            weapon.transform.localRotation = Quaternion.identity;

            CreateWeaponPrimitive("Hilt", weapon.transform, PrimitiveType.Cube, hiltMat,
                new Vector3(0f, 0f, -0.02f), new Vector3(0.035f, 0.035f, 0.22f));
            CreateWeaponPrimitive("Guard", weapon.transform, PrimitiveType.Cube, hiltMat,
                new Vector3(0f, 0f, 0.10f), new Vector3(0.09f, 0.09f, 0.025f));
            CreateWeaponPrimitive("Blade", weapon.transform, PrimitiveType.Cube, bladeMat,
                new Vector3(0f, 0.01f, 0.10f + 0.36f * lengthScale), new Vector3(0.022f, 0.055f, 0.72f * lengthScale));
        }

        private static void BuildSentinelHalberd(Transform handJoint, Material steelMat, Material accentMat)
        {
            GameObject weapon = new GameObject("SentinelHalberd");
            weapon.transform.SetParent(handJoint, false);

            CreateWeaponPrimitive("Shaft", weapon.transform, PrimitiveType.Cube, accentMat,
                new Vector3(0f, 0f, 0.25f), new Vector3(0.045f, 0.045f, 1.35f));
            CreateWeaponPrimitive("AxeHead", weapon.transform, PrimitiveType.Cube, steelMat,
                new Vector3(0f, 0.07f, 0.85f), new Vector3(0.03f, 0.24f, 0.30f));
            CreateWeaponPrimitive("SpearTip", weapon.transform, PrimitiveType.Cube, steelMat,
                new Vector3(0f, 0f, 1.02f), new Vector3(0.035f, 0.06f, 0.26f));
        }

        private static void BuildCrossbowRifle(Transform handJoint, Material steelMat, Material accentMat)
        {
            GameObject weapon = new GameObject("GunnerCrossbow");
            weapon.transform.SetParent(handJoint, false);

            CreateWeaponPrimitive("Stock", weapon.transform, PrimitiveType.Cube, steelMat,
                new Vector3(0f, 0.02f, 0.22f), new Vector3(0.08f, 0.09f, 0.65f));
            CreateWeaponPrimitive("BowArm", weapon.transform, PrimitiveType.Cube, accentMat,
                new Vector3(0f, 0.03f, 0.50f), new Vector3(0.55f, 0.045f, 0.06f));
            CreateWeaponPrimitive("CoreGlow", weapon.transform, PrimitiveType.Cube, accentMat,
                new Vector3(0f, 0.07f, 0.35f), new Vector3(0.05f, 0.04f, 0.32f));
        }

        private static void BuildBossGreatsword(Transform handJoint, Material steelMat, Material accentMat)
        {
            GameObject weapon = new GameObject("BossGreatsword");
            weapon.transform.SetParent(handJoint, false);

            CreateWeaponPrimitive("Hilt", weapon.transform, PrimitiveType.Cube, accentMat,
                new Vector3(0f, 0f, -0.04f), new Vector3(0.05f, 0.05f, 0.3f));
            CreateWeaponPrimitive("Crossguard", weapon.transform, PrimitiveType.Cube, accentMat,
                new Vector3(0f, 0f, 0.12f), new Vector3(0.24f, 0.07f, 0.05f));
            CreateWeaponPrimitive("Blade", weapon.transform, PrimitiveType.Cube, steelMat,
                new Vector3(0f, 0f, 0.64f), new Vector3(0.05f, 0.13f, 0.98f));
        }

        private static void CreateWeaponPrimitive(string name, Transform parent, PrimitiveType type, Material mat, Vector3 localPos, Vector3 localScale)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = localScale;
            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void AttachWorldAlignedPart(string name, Transform boneParent, PrimitiveType type, Material mat, Vector3 worldPos, Vector3 worldScale, Quaternion? worldRot = null)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.transform.position = worldPos;
            obj.transform.rotation = worldRot ?? Quaternion.identity;
            obj.transform.localScale = worldScale;
            obj.transform.SetParent(boneParent, true);

            MeshRenderer mr = obj.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        private static void SetChildActive(Transform root, string childName, bool active)
        {
            Transform found = FindDeepChild(root, childName);
            if (found != null)
            {
                found.gameObject.SetActive(active);
            }
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent.name == name)
            {
                return parent;
            }

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform result = FindDeepChild(parent.GetChild(i), name);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }
            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folder))
            {
                AssetDatabase.CreateFolder(parent, folder);
            }
        }

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            return c;
        }
    }
}
