using NUnit.Framework;
using UnityEngine;
using Why.Frontier;

namespace Why.Tests
{
    public sealed class PersonDrivesTests
    {
        [Test]
        public void CanonicalForceCountsAndOriginalNamesMatchSpecification()
        {
            Assert.AreEqual(5, PersonDrivesMath.ForceCount);
            CollectionAssert.AreEqual(new[] { "Starvation", "Isolation", "Murder", "Exposure", "Childless" }, PersonDrivesMath.FearNames);
            CollectionAssert.AreEqual(new[] { "Food", "Collective", "Law", "Shelter", "Sex" }, PersonDrivesMath.DesireNames);
            Assert.AreEqual(5, PersonDrivesMath.FearColors.Length);
            Assert.AreEqual(5, PersonDrivesMath.DesireColors.Length);
        }

        [Test]
        public void FearCurvesPushFromBehindThroughRearSkullBaseIntoLimbicBrain()
        {
            Vector3 mind = new Vector3(0f, 0.69f, 0f);
            float scale = PersonHead.Larger;
            Quaternion turn = Quaternion.identity;
            Vector3 nape = mind + new Vector3(0f, -0.20f, -0.30f);
            Vector3 limbic = PersonDrivesMath.LimbicTarget(mind, turn, scale);

            Assert.Less(limbic.z, mind.z, "Limbic brain target must lie in the posterior cranial vault.");
            Assert.Less(limbic.y, mind.y, "Limbic brain target must lie in the lower cranial vault.");

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                PersonDrivesMath.FearCurve(i, 1, nape, limbic, turn, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                Assert.Less(p0.z, nape.z - 0.5f, $"Fear force {i} must originate well behind the rear base of the skull.");
                Assert.Less(Vector3.Distance(p2, nape), 0.14f, $"Fear force {i} must funnel through the rear base of the skull (Nape).");
                Assert.Less(Vector3.Distance(p3, limbic), 0.05f, $"Fear force {i} must push onto the limbic brain core.");
                Assert.Greater(p3.z, p2.z, $"Fear force {i} must push forward into the limbic brain.");
                Assert.IsFalse(float.IsNaN(p0.x) || float.IsNaN(p3.z));
            }
        }

        [Test]
        public void DesireCurvesEmergeFromFrontalCortexAndExtendOutwardForward()
        {
            Vector3 mind = new Vector3(0f, 0.69f, 0f);
            float scale = PersonHead.Larger;
            Quaternion turn = Quaternion.identity;
            Vector3 brow = mind + new Vector3(0f, -0.07f, 0.34f);
            Vector3 frontal = PersonDrivesMath.FrontalOrigin(mind, turn, scale);

            Assert.Greater(frontal.z, mind.z, "Frontal cortex origin must lie in the anterior cranial vault.");

            for (int i = 0; i < PersonDrivesMath.ForceCount; i++)
            {
                PersonDrivesMath.DesireCurve(i, 1, frontal, brow, turn, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                Assert.Less(Vector3.Distance(p0, frontal), 0.05f, $"Desire force {i} must originate inside the frontal cortex.");
                Assert.Less(Vector3.Distance(p1, brow), 0.14f, $"Desire force {i} must emerge cleanly through the brow/frontal surface.");
                Assert.Greater(p3.z, brow.z + 0.6f, $"Desire force {i} must extend outward forward ahead of the actor.");
                Assert.IsFalse(float.IsNaN(p0.x) || float.IsNaN(p3.z));
            }
        }

        [Test]
        public void ConcentricWageOrbitIsFlatWhileEntrepreneurialClimbIsSteep()
        {
            Vector3 center = new Vector3(0f, 0.25f, 2f);
            for (int q = 0; q < 4; q++)
            {
                PersonDrivesMath.ConcentricArc(center, 0.62f, 0.20f, q, out Vector3 p0, out Vector3 p1, out Vector3 p2, out Vector3 p3);
                Assert.AreEqual(center.y + 0.20f, p0.y, 1e-4f);
                Assert.AreEqual(center.y + 0.20f, p3.y, 1e-4f);
            }

            PersonDrivesMath.WealthClimbCurve(new Vector3(0f, 0.62f, 0.34f), center, 0.72f, out Vector3 c0, out Vector3 c1, out Vector3 c2, out Vector3 c3);
            Assert.Greater(c3.y - c0.y, 1.2f, "Entrepreneurial wealth climb must rise steeply above the concentric wage orbit.");
            Assert.Greater(c3.z, center.z, "Wealth climb must advance forward past the company hill.");
        }

        [Test]
        public void DrivesStateDefaultsOff()
        {
            PersonDrivesLayer.ResetState();
            Assert.IsFalse(PersonDrivesLayer.CleanMode);
            Assert.AreEqual(0f, PersonDrivesLayer.FearAlpha);
            Assert.AreEqual(0f, PersonDrivesLayer.DesireAlpha);
            Assert.AreEqual(0f, PersonDrivesLayer.PathsAlpha);
        }
    }
}
