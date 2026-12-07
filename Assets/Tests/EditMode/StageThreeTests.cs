// Assets/Tests/EditMode/StageThreeTests.cs
// Hall II stage 3: digging in the yard, washing at the basin, the Roman guide's extra step and the night tour.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;

namespace RL.Tests
{
    public class StageThreeTests
    {
        [Test] public void OnlyLaterHalls_DigTheirShards()
        {
            Assert.IsFalse(Excavation.Dug(1), "Egyptian shards come from the crates");
            Assert.IsTrue(Excavation.Dug(2));
        }

        [Test] public void Digging_FindsMuddyShards_EveryFewStrokes()
        {
            var s = new SaveData(); int strokes = 0;
            for (int i = 1; i < Balance.DigStrokesPerFind; i++)
                Assert.AreEqual(0, Excavation.Dig(s, ref strokes, 6), "no find before the last stroke");
            Assert.AreEqual(Balance.ShardsPerFind, Excavation.Dig(s, ref strokes, 6));
            Assert.AreEqual(0, strokes, "the pit starts over after a find");
            Assert.AreEqual(Balance.ShardsPerFind, s.carriedDirty);
            Assert.AreEqual(0, s.carriedShards, "dug shards are not clean yet");
        }

        [Test] public void Digging_StopsAtTheSatchelSize_CountingCleanAndMuddy()
        {
            var s = new SaveData { carriedShards = 4, carriedDirty = 1 }; int strokes = 0;
            for (int i = 0; i < Balance.DigStrokesPerFind; i++) Excavation.Dig(s, ref strokes, 6);
            Assert.AreEqual(6, Excavation.Carried(s), "only one more fits");
            Assert.AreEqual(0, Excavation.Dig(s, ref strokes, 6));
            Assert.AreEqual(0, strokes, "a full satchel does not count strokes");
        }

        [Test] public void Washing_MakesEveryShardClean()
        {
            var s = new SaveData { carriedShards = 1, carriedDirty = 3 };
            Assert.AreEqual(3, Excavation.Wash(s));
            Assert.AreEqual(4, s.carriedShards);
            Assert.AreEqual(0, s.carriedDirty);
            Assert.AreEqual(0, Excavation.Wash(s));
        }

        [Test] public void OldSaves_LoadWithNoMuddyShards()
        {
            var s = SaveCodec.FromJson("{\"version\":1,\"carriedShards\":3}");
            Assert.AreEqual(3, s.carriedShards);
            Assert.AreEqual(0, s.carriedDirty);
        }

        static SaveData RomanCase()
        {
            var s = new SaveData { tutorialDone = true, active = new ActiveCaseSave { caseId = "R1" } };
            return s;
        }

        [Test] public void RomanGuide_DigThenWashThenDeliver()
        {
            var s = RomanCase();
            Assert.AreEqual(GuideStep.TakeShards, Onboarding.Next(s, 4, 6, hall: 2));
            s.carriedDirty = 2;
            Assert.AreEqual(GuideStep.TakeShards, Onboarding.Next(s, 4, 6, hall: 2), "not enough yet: keep digging");
            s.carriedDirty = 4;
            Assert.AreEqual(GuideStep.WashShards, Onboarding.Next(s, 4, 6, hall: 2));
            Excavation.Wash(s);
            Assert.AreEqual(GuideStep.DeliverShards, Onboarding.Next(s, 4, 6, hall: 2));
        }

        [Test] public void RomanGuide_HasSixNumberedSteps_EgyptFive()
        {
            Assert.AreEqual(5, Onboarding.StepCount(1));
            Assert.AreEqual(6, Onboarding.StepCount(2));
            var roman = new[] { GuideStep.TakeShards, GuideStep.WashShards, GuideStep.DeliverShards, GuideStep.OpenCase, GuideStep.PickUpArtifact, GuideStep.DisplayArtifact };
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6 }, roman.Select(g => Onboarding.Number(g, 2)).ToArray());
            foreach (var g in roman) Assert.IsNotEmpty(Onboarding.Text(g, false, true, 2));
            Assert.AreEqual(2, Onboarding.Number(GuideStep.DeliverShards, 1), "Egypt's numbering is unchanged");
        }

        // ---------------------------------------------------------------- night tour
        [Test] public void NightTour_NeedsThreeDisplays()
        {
            Assert.IsFalse(NightTour.Available(2));
            Assert.IsTrue(NightTour.Available(3));
            Assert.IsEmpty(NightTour.PickStops(new List<string> { "T1", "T2" }));
        }

        [Test] public void NightTour_StopsAreSpreadOut_AndIncludeTheNewest()
        {
            var shown = new List<string> { "T1", "T2", "T3", "M1", "M2", "M3", "E1", "E2", "R1" };
            var stops = NightTour.PickStops(shown);
            Assert.AreEqual(Balance.TourMaxStops, stops.Count);
            Assert.AreEqual(stops.Count, stops.Distinct().Count());
            Assert.Contains("R1", stops, "the newest piece is always shown");
            Assert.That(stops.Count(id => id.StartsWith("T")), Is.LessThanOrEqualTo(1), "not all from the first room");
            CollectionAssert.AreEqual(new[] { "T1", "T2", "T3" }, NightTour.PickStops(new List<string> { "T1", "T2", "T3" }));
        }

        [Test] public void NightTour_BonusOnlyForTheWholeTour()
        {
            Assert.AreEqual(Balance.TourFinishBonus, NightTour.EndBonus(4, 4));
            Assert.AreEqual(0, NightTour.EndBonus(3, 4), "dawn came first: tips only");
            Assert.AreEqual(Balance.TourRating, NightTour.EndRating(4, 4));
            Assert.AreEqual(0f, NightTour.EndRating(2, 4));
            Assert.AreEqual(0, NightTour.EndBonus(0, 0));
        }
    }
}
