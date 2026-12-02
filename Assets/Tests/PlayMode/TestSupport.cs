using System.Collections;
using System.Collections.Generic;
using Mario.Data;
using Mario.Gameplay.Player;
using Mario.Presentation;
using UnityEngine;

namespace Mario.Tests.PlayMode
{
    /// <summary>테스트용 가짜 입력. 테스트가 직접 값을 넣는다.</summary>
    public sealed class FakePlayerInput : IPlayerInput
    {
        bool jumpPressed;

        public float MoveX { get; set; }

        public bool RunHeld { get; set; }

        public bool JumpHeld { get; set; }

        public bool DownHeld { get; set; }

        /// <summary>점프 버튼을 누른다 (누른 채로 유지).</summary>
        public void PressJump()
        {
            jumpPressed = true;
            JumpHeld = true;
        }

        public bool ConsumeJumpPressed()
        {
            bool pressed = jumpPressed;
            jumpPressed = false;
            return pressed;
        }
    }

    /// <summary>
    /// 테스트 장면을 코드로 만든다. 플레이어 구성은 Player.prefab(MarioProjectSetup)과 같다.
    /// </summary>
    public sealed class TestStage
    {
        public const float PlayerHeight = 1.6f;
        public const float PlayerRadius = 0.4f;

        readonly List<Object> created = new List<Object>();

        public PlayerMovementSettings Settings { get; private set; }

        public TestStage()
        {
            Settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            created.Add(Settings);
        }

        /// <summary>윗면 높이 topY, X 범위 [fromX, toX]인 땅 상자를 만든다.</summary>
        public GameObject Ground(float fromX, float toX, float topY = 0f, float thickness = 1f)
        {
            float width = toX - fromX;
            return Box(new Vector3(fromX + width * 0.5f, topY - thickness * 0.5f, 0f), new Vector3(width, thickness, 2f));
        }

        public GameObject Box(Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TestBox";
            go.layer = LayerMask.NameToLayer("Ground");
            go.transform.position = center;
            go.transform.localScale = size;
            created.Add(go);
            return go;
        }

        public (PlayerMotor motor, FakePlayerInput input) Player(Vector3 feetPosition)
        {
            var go = new GameObject("TestPlayer");
            go.layer = LayerMask.NameToLayer("Player");
            go.transform.position = feetPosition;

            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, PlayerHeight * 0.5f, 0f);
            capsule.height = PlayerHeight;
            capsule.radius = PlayerRadius;
            var material = new PhysicsMaterial("NoFriction")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            capsule.sharedMaterial = material;
            created.Add(material);

            go.AddComponent<Rigidbody>();
            go.AddComponent<GroundSensor>();
            var motor = go.AddComponent<PlayerMotor>();
            go.AddComponent<ScreenLeftBound>();

            var input = new FakePlayerInput();
            motor.Configure(Settings, input);
            created.Add(go);
            return (motor, input);
        }

        public CameraFollow Camera(PlayerMotor target, float minX, float maxX)
        {
            var go = new GameObject("TestCamera");
            go.transform.position = new Vector3(0f, 4f, -15f);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.aspect = 16f / 9f;
            var follow = go.AddComponent<CameraFollow>();
            follow.Configure(target, Settings, minX, maxX);
            created.Add(go);
            return follow;
        }

        public void Dispose()
        {
            foreach (var obj in created)
            {
                if (obj != null)
                {
                    Object.Destroy(obj);
                }
            }

            created.Clear();
        }

        /// <summary>고정 물리 스텝 n번을 기다린다.</summary>
        public static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForFixedUpdate();
            }
        }

        public static int StepsFor(float seconds)
        {
            return Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
        }
    }
}
