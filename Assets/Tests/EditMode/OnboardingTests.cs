// Assets/Tests/EditMode/OnboardingTests.cs
// Day 23: the guide banner walks a new player through T1 in order: take shards, carry them to Bench 1, open the
// case, pick up the artifact, display it. After the first display it never shows again.
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class OnboardingTests
    {
        static SaveData FreshT1() { var s = SaveCodec.Fresh(); s.active = new ActiveCaseSave { caseId = "T1" }; return s; }

        [Test] public void T1_StepsInOrder()
        {
            var s = FreshT1();
            Assert.AreEqual(GuideStep.TakeShards, Onboarding.Next(s, 3, 6));
            s.carriedShards = 2;                                   // one crate visit gives 2: T1 needs 3
            Assert.AreEqual(GuideStep.TakeShards, Onboarding.Next(s, 3, 6));
            s.carriedShards = 4;
            Assert.AreEqual(GuideStep.DeliverShards, Onboarding.Next(s, 3, 6));
            s.carriedShards = 1; s.active.shardsDelivered = 3;
            Assert.AreEqual(GuideStep.OpenCase, Onboarding.Next(s, 3, 6));
            s.active = new ActiveCaseSave { caseId = "T2" }; s.waiting.Add("T1");
            Assert.AreEqual(GuideStep.PickUpArtifact, Onboarding.Next(s, 5, 6));
            s.waiting.Clear(); s.carriedArtifact.Add("T1");
            Assert.AreEqual(GuideStep.DisplayArtifact, Onboarding.Next(s, 5, 6));
            s.carriedArtifact.Clear(); s.tutorialDone = true;      // Game.DisplayArtifact sets this
            Assert.AreEqual(GuideStep.None, Onboarding.Next(s, 5, 6));
        }

        [Test] public void FullSatchel_SaysDeliver()
        {
            var s = FreshT1(); s.carriedShards = 6;
            Assert.AreEqual(GuideStep.DeliverShards, Onboarding.Next(s, 8, 6));
        }

        [Test] public void EveryStep_HasText()
        {
            for (var g = GuideStep.TakeShards; g <= GuideStep.DisplayArtifact; g++)
            {
                Assert.IsNotEmpty(Onboarding.Text(g, true, true));
                Assert.That(Onboarding.Number(g), Is.InRange(1, Onboarding.StepCount(1)));
            }
        }
    }
}
