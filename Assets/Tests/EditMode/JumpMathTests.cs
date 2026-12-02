using Mario.Data;
using Mario.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Mario.Tests.EditMode
{
    public class JumpMathTests
    {
        [Test]
        public void Gravity_And_InitialVelocity_Match_Height()
        {
            Assert.That(JumpMath.Gravity(4f, 0.4f), Is.EqualTo(50f).Within(1e-4f));
            Assert.That(JumpMath.InitialVelocity(4f, 0.4f), Is.EqualTo(20f).Within(1e-4f));

            // v0² / 2g 는 원래 높이와 같아야 한다.
            float g = JumpMath.Gravity(4f, 0.4f);
            float v0 = JumpMath.InitialVelocity(4f, 0.4f);
            Assert.That(v0 * v0 / (2f * g), Is.EqualTo(4f).Within(1e-4f));
        }

        [Test]
        public void CutVelocity_BelowMinHeight_ReachesExactlyMinHeight()
        {
            const float g = 50f;
            float v = JumpMath.CutVelocity(19f, 0.4f, 1.5f, g);

            float apexAboveStart = 0.4f + v * v / (2f * g);
            Assert.That(apexAboveStart, Is.EqualTo(1.5f).Within(1e-4f));
        }

        [Test]
        public void CutVelocity_AboveMinHeight_StopsAscent()
        {
            Assert.That(JumpMath.CutVelocity(8f, 2f, 1.5f, 50f), Is.EqualTo(0f));
        }

        [Test]
        public void CutVelocity_NeverIncreasesSpeed()
        {
            Assert.That(JumpMath.CutVelocity(3f, 0.1f, 1.5f, 50f), Is.EqualTo(3f));
        }

        [Test]
        public void CutVelocity_Falling_IsUnchanged()
        {
            Assert.That(JumpMath.CutVelocity(-5f, 0.5f, 1.5f, 50f), Is.EqualTo(-5f));
        }
    }

    public class PlayerMovementSettingsTests
    {
        [Test]
        public void Defaults_Match_Spec()
        {
            var s = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            try
            {
                Assert.That(s.walkMaxSpeed, Is.EqualTo(6f));
                Assert.That(s.runMaxSpeed, Is.EqualTo(10f));
                Assert.That(s.groundAcceleration, Is.EqualTo(40f));
                Assert.That(s.groundDeceleration, Is.EqualTo(50f));
                Assert.That(s.airAccelerationRatio, Is.EqualTo(0.6f));
                Assert.That(s.maxJumpHeight, Is.EqualTo(4f));
                Assert.That(s.minJumpHeight, Is.EqualTo(1.5f));
                Assert.That(s.maxFallSpeed, Is.EqualTo(20f));
                Assert.That(s.coyoteTime, Is.EqualTo(0.1f));
                Assert.That(s.jumpBufferTime, Is.EqualTo(0.1f));
                Assert.That(s.cameraLookAheadRatio, Is.EqualTo(0.3f));
            }
            finally
            {
                Object.DestroyImmediate(s);
            }
        }
    }
}
