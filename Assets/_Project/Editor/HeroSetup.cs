using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Mario.EditorTools
{
    /// <summary>
    /// VARCO 3D로 리깅·애니메이션한 주인공(Hero_Mario_Rig, Anim_*)을 Unity에서 쓸 수 있게 설정한다.
    /// 1) 각 Anim FBX의 클립 이름과 반복 설정, 2) Animator Controller 생성.
    /// 모든 FBX가 같은 뼈대 이름(Root/Hips/...)을 쓰므로 Generic 리그로 클립을 공유한다.
    /// </summary>
    public static class HeroSetup
    {
        public const string HeroDir = "Assets/_Project/Art/Models/Hero";
        /// <summary>
        /// 주인공 몸(메시+뼈대)으로 쓰는 FBX. 별도 Rig FBX(T-포즈)는 애니메이션 FBX와 본 축이 달라서
        /// 클립이 맞지 않는다. 애니메이션 FBX끼리는 같은 뼈대라 Anim_Idle의 몸에 모든 클립이 맞는다.
        /// </summary>
        public const string RigFbx = HeroDir + "/Anim_Idle.fbx";
        public const string ControllerPath = "Assets/_Project/Art/Animation/Hero.controller";

        struct ClipSpec
        {
            public string File;
            public string Name;
            public bool Loop;

            public ClipSpec(string file, string name, bool loop)
            {
                File = file;
                Name = name;
                Loop = loop;
            }
        }

        static readonly ClipSpec[] Clips =
        {
            new ClipSpec("Anim_Idle", "Idle", true),
            new ClipSpec("Anim_Walk", "Walk", true),
            // 처음 쓰던 1.6초짜리 run 클립: 반복이 깔끔하지만 몸이 90° 돌아 있어 PlayerAnimator가 -90°로 보정한다.
            // (forward_run_2는 6.9초 중 첫 1초가 서 있다가 달리기 시작하는 구간이라 반복용으로 부적합했다)
            new ClipSpec("Anim_Run", "Run", true),
            new ClipSpec("Anim_Jump", "Jump", false),
            new ClipSpec("Anim_Fall", "Fall", true),
            new ClipSpec("Anim_Cheer", "Cheer", false),
        };

        [MenuItem("Mario/Setup/Hero Animator")]
        public static AnimatorController EnsureController()
        {
            foreach (var spec in Clips)
            {
                ConfigureClip($"{HeroDir}/{spec.File}.fbx", spec);
            }

            var idle = LoadClip("Anim_Idle", "Idle");
            var walk = LoadClip("Anim_Walk", "Walk");
            var run = LoadClip("Anim_Run", "Run");
            var jump = LoadClip("Anim_Jump", "Jump");
            var fall = LoadClip("Anim_Fall", "Fall");
            var cheer = LoadClip("Anim_Cheer", "Cheer");

            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            if (File.Exists(ControllerPath))
            {
                AssetDatabase.DeleteAsset(ControllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Grounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalSpeed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Cheer", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idleState = machine.AddState("Idle");
            idleState.motion = idle;
            var walkState = machine.AddState("Walk");
            walkState.motion = walk;
            walkState.speed = 1.6f;
            var runState = machine.AddState("Run");
            runState.motion = run;
            runState.speed = 1.2f;
            var jumpState = machine.AddState("Jump");
            jumpState.motion = jump;
            jumpState.speed = 2.5f;
            var fallState = machine.AddState("Fall");
            fallState.motion = fall;
            fallState.speed = 1.6f;
            var cheerState = machine.AddState("Cheer");
            cheerState.motion = cheer;
            machine.defaultState = idleState;

            Link(idleState, walkState, AnimatorConditionMode.Greater, 0.3f, "Speed");
            Link(walkState, idleState, AnimatorConditionMode.Less, 0.2f, "Speed");
            Link(walkState, runState, AnimatorConditionMode.Greater, 7f, "Speed");
            Link(runState, walkState, AnimatorConditionMode.Less, 6.5f, "Speed");

            var anyJump = machine.AddAnyStateTransition(jumpState);
            anyJump.hasExitTime = false;
            anyJump.duration = 0.08f;
            anyJump.canTransitionToSelf = false;
            anyJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            anyJump.AddCondition(AnimatorConditionMode.Greater, -1f, "VerticalSpeed");

            // 떨어지는 중(위로 올라가지 않을 때)에는 낙하 자세. 점프 정점 뒤나 낭떠러지에서 걸어 나갈 때 쓴다.
            var anyFall = machine.AddAnyStateTransition(fallState);
            anyFall.hasExitTime = false;
            anyFall.duration = 0.12f;
            anyFall.canTransitionToSelf = false;
            anyFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "Grounded");
            anyFall.AddCondition(AnimatorConditionMode.Less, -1f, "VerticalSpeed");

            var land = jumpState.AddTransition(idleState);
            land.hasExitTime = false;
            land.duration = 0.1f;
            land.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var landFromFall = fallState.AddTransition(idleState);
            landFromFall.hasExitTime = false;
            landFromFall.duration = 0.08f;
            landFromFall.AddCondition(AnimatorConditionMode.If, 0f, "Grounded");

            var anyCheer = machine.AddAnyStateTransition(cheerState);
            anyCheer.hasExitTime = false;
            anyCheer.duration = 0.1f;
            anyCheer.canTransitionToSelf = false;
            anyCheer.AddCondition(AnimatorConditionMode.If, 0f, "Cheer");

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hero] Animator Controller를 만들었습니다.");
            return controller;
        }

        static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.1f;
            transition.AddCondition(mode, threshold, parameter);
        }

        static void ConfigureClip(string path, ClipSpec spec)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null)
            {
                throw new FileNotFoundException("애니메이션 FBX를 찾을 수 없습니다.", path);
            }

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = spec.Name;
                clip.loopTime = spec.Loop;
                clip.loopPose = spec.Loop;
                clip.lockRootRotation = true;
                clip.lockRootHeightY = true;
                clip.lockRootPositionXZ = true;
            }

            importer.animationType = ModelImporterAnimationType.Generic;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static AnimationClip LoadClip(string file, string clipName)
        {
            string path = $"{HeroDir}/{file}.fbx";
            var clip = AssetDatabase.LoadAllAssetsAtPath(path)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => c.name == clipName);
            if (clip == null)
            {
                throw new FileNotFoundException($"클립 '{clipName}'을 {path}에서 찾지 못했습니다.");
            }

            return clip;
        }
    }
}
