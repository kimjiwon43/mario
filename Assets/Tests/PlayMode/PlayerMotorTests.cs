using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mario.Tests.PlayMode
{
    /// <summary>001 플레이어 이동 인수 조건 (docs/specs/001-player-movement/spec.md §6).</summary>
    public class PlayerMotorTests
    {
        TestStage stage;

        [SetUp]
        public void SetUp()
        {
            stage = new TestStage();
        }

        [TearDown]
        public void TearDown()
        {
            Application.targetFrameRate = -1;
            stage.Dispose();
        }

        // AC-1 (FR-001, FR-003)
        [UnityTest]
        public IEnumerator Walk_ReachesMaxSpeed_ThenStops()
        {
            stage.Ground(-50f, 200f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);
            Assert.That(motor.IsGrounded, Is.True, "시작 시 땅에 서 있어야 한다");

            input.MoveX = 1f;
            yield return TestStage.Steps(TestStage.StepsFor(1f));
            Assert.That(motor.Velocity.x, Is.EqualTo(stage.Settings.walkMaxSpeed).Within(0.05f));

            input.MoveX = 0f;
            yield return TestStage.Steps(TestStage.StepsFor(0.5f));
            Assert.That(Mathf.Abs(motor.Velocity.x), Is.LessThan(0.01f));
        }

        // AC-2 (FR-002)
        [UnityTest]
        public IEnumerator Run_DoesNotExceedRunMaxSpeed()
        {
            stage.Ground(-50f, 200f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);

            input.MoveX = 1f;
            input.RunHeld = true;
            float maxSeen = 0f;
            for (int i = 0; i < TestStage.StepsFor(2f); i++)
            {
                yield return new WaitForFixedUpdate();
                maxSeen = Mathf.Max(maxSeen, motor.Velocity.x);
            }

            Assert.That(motor.Velocity.x, Is.EqualTo(stage.Settings.runMaxSpeed).Within(0.05f));
            Assert.That(maxSeen, Is.LessThanOrEqualTo(stage.Settings.runMaxSpeed + 1e-3f));
        }

        // AC-3 (FR-004, FR-005)
        [UnityTest]
        public IEnumerator Jump_Height_Full_And_Short()
        {
            stage.Ground(-50f, 50f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);

            float fullHeight = 0f;
            yield return MeasureJump(motor, input, releaseAfterTakeoff: false, h => fullHeight = h);
            Assert.That(fullHeight, Is.EqualTo(stage.Settings.maxJumpHeight).Within(0.2f), "끝까지 누른 점프");

            yield return TestStage.Steps(10);

            float shortHeight = 0f;
            yield return MeasureJump(motor, input, releaseAfterTakeoff: true, h => shortHeight = h);
            Assert.That(shortHeight, Is.EqualTo(stage.Settings.minJumpHeight).Within(0.2f), "바로 뗀 점프");
        }

        // AC-4 (FR-006)
        [UnityTest]
        public IEnumerator CoyoteTime_AllowsLateJump()
        {
            stage.Ground(-20f, 5f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);

            input.MoveX = 1f;
            yield return WaitUntilLeftGround(motor);

            yield return TestStage.Steps(TestStage.StepsFor(0.05f) - 1);
            input.PressJump();
            yield return TestStage.Steps(2);

            Assert.That(motor.JumpCount, Is.EqualTo(1), "떨어진 지 0.05초 뒤 점프는 실행되어야 한다");
        }

        // AC-4 (FR-006) 반대 경우
        [UnityTest]
        public IEnumerator CoyoteTime_Expired_NoJump()
        {
            stage.Ground(-20f, 5f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);

            input.MoveX = 1f;
            yield return WaitUntilLeftGround(motor);

            yield return TestStage.Steps(TestStage.StepsFor(0.2f));
            input.PressJump();
            yield return TestStage.Steps(5);

            Assert.That(motor.JumpCount, Is.EqualTo(0), "떨어진 지 0.2초 뒤 점프는 실행되지 않아야 한다");
        }

        // AC-5 (FR-007)
        [UnityTest]
        public IEnumerator JumpBuffer_JumpsOnLanding()
        {
            stage.Ground(-50f, 50f);
            var (motor, input) = stage.Player(new Vector3(0f, 3f, 0f));

            bool pressed = false;
            int groundedStepsAfterPress = 0;
            for (int i = 0; i < TestStage.StepsFor(2f) && motor.JumpCount == 0; i++)
            {
                yield return new WaitForFixedUpdate();
                float y = motor.Body.position.y;
                float vy = motor.Velocity.y;
                if (!pressed && vy < 0f && y / -vy <= 0.05f)
                {
                    input.PressJump();
                    pressed = true;
                }
                else if (pressed && motor.IsGrounded)
                {
                    groundedStepsAfterPress++;
                }
            }

            Assert.That(pressed, Is.True, "착지 직전에 점프를 눌러야 한다");
            Assert.That(motor.JumpCount, Is.EqualTo(1), "버퍼된 점프가 착지 시 실행되어야 한다");
            Assert.That(groundedStepsAfterPress, Is.LessThanOrEqualTo(1), "착지 즉시 점프해야 한다");
        }

        // AC-6 (FR-009)
        [UnityTest]
        public IEnumerator FallSpeed_IsClamped()
        {
            stage.Ground(-50f, -40f);
            var (motor, _) = stage.Player(new Vector3(0f, 200f, 0f));

            float minVy = 0f;
            for (int i = 0; i < TestStage.StepsFor(3f); i++)
            {
                yield return new WaitForFixedUpdate();
                minVy = Mathf.Min(minVy, motor.Velocity.y, motor.Body.linearVelocity.y);
            }

            Assert.That(minVy, Is.GreaterThanOrEqualTo(-stage.Settings.maxFallSpeed - 1e-3f));
            Assert.That(minVy, Is.LessThan(-stage.Settings.maxFallSpeed + 0.5f), "최대 낙하 속도까지는 가속해야 한다");
        }

        // AC-7 (FR-011)
        [UnityTest]
        public IEnumerator Ceiling_StopsAscent()
        {
            stage.Ground(-50f, 50f);
            const float ceilingGap = 2f;
            float ceilingBottom = TestStage.PlayerHeight + ceilingGap;
            stage.Box(new Vector3(0f, ceilingBottom + 0.5f, 0f), new Vector3(6f, 1f, 2f));
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));
            yield return TestStage.Steps(5);

            float startY = motor.Body.position.y;
            input.PressJump();
            float maxRise = 0f;
            bool landedAgain = false;
            for (int i = 0; i < TestStage.StepsFor(1.5f); i++)
            {
                yield return new WaitForFixedUpdate();
                maxRise = Mathf.Max(maxRise, motor.Body.position.y - startY);
                if (i > 5 && motor.IsGrounded)
                {
                    landedAgain = true;
                    break;
                }
            }

            Assert.That(maxRise, Is.InRange(ceilingGap - 0.15f, ceilingGap + 0.05f), "천장 높이에서 멈춰야 한다");
            Assert.That(landedAgain, Is.True, "천장에 닿은 뒤 떨어져 다시 착지해야 한다");
        }

        // AC-9 (FR-014)
        [UnityTest]
        public IEnumerator ZPosition_AlwaysZero()
        {
            stage.Ground(-50f, 50f);
            stage.Box(new Vector3(6f, 3f, 0f), new Vector3(1f, 6f, 2f));
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));

            input.MoveX = 1f;
            input.RunHeld = true;
            float maxAbsZ = 0f;
            for (int i = 0; i < TestStage.StepsFor(3f); i++)
            {
                if (i % 20 == 0)
                {
                    input.PressJump();
                }

                yield return new WaitForFixedUpdate();
                maxAbsZ = Mathf.Max(maxAbsZ, Mathf.Abs(motor.Body.position.z), Mathf.Abs(motor.transform.position.z));
            }

            Assert.That(maxAbsZ, Is.LessThan(1e-4f));
        }

        // NFR-002
        [UnityTest]
        public IEnumerator Jump_Height_SameAcrossFrameRates()
        {
            stage.Ground(-50f, 50f);
            var (motor, input) = stage.Player(new Vector3(0f, 0.01f, 0f));

            Application.targetFrameRate = 30;
            yield return TestStage.Steps(5);
            float at30 = 0f;
            yield return MeasureJump(motor, input, releaseAfterTakeoff: false, h => at30 = h);

            Application.targetFrameRate = 144;
            yield return TestStage.Steps(10);
            float at144 = 0f;
            yield return MeasureJump(motor, input, releaseAfterTakeoff: false, h => at144 = h);

            Assert.That(Mathf.Abs(at30 - at144) / at30, Is.LessThan(0.05f));
        }

        static IEnumerator WaitUntilLeftGround(Gameplay.Player.PlayerMotor motor)
        {
            for (int i = 0; i < TestStage.StepsFor(5f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (!motor.IsGrounded)
                {
                    yield break;
                }
            }

            Assert.Fail("발판 끝에서 떨어지지 않았다");
        }

        static IEnumerator MeasureJump(Gameplay.Player.PlayerMotor motor, FakePlayerInput input, bool releaseAfterTakeoff, System.Action<float> report)
        {
            Assert.That(motor.IsGrounded, Is.True, "점프 측정은 땅에서 시작해야 한다");
            float startY = motor.Body.position.y;
            int jumpsBefore = motor.JumpCount;
            input.PressJump();

            float maxRise = 0f;
            bool released = false;
            for (int i = 0; i < TestStage.StepsFor(2f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (releaseAfterTakeoff && !released && motor.JumpCount > jumpsBefore)
                {
                    input.JumpHeld = false;
                    released = true;
                }

                maxRise = Mathf.Max(maxRise, motor.Body.position.y - startY);
                if (i > 5 && motor.IsGrounded)
                {
                    break;
                }
            }

            input.JumpHeld = false;
            Assert.That(motor.JumpCount, Is.EqualTo(jumpsBefore + 1), "점프가 실행되어야 한다");
            report(maxRise);
        }
    }
}
