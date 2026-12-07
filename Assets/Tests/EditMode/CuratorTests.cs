// Assets/Tests/EditMode/CuratorTests.cs
// Day 20 (QA EC-05) in code: playing Hall I in order with the reference solutions completes the three curator
// requests in order, each pays its coins and rating exactly once, and after the third there is no request left.
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using RL.Core;
using UnityEngine;

namespace RL.Tests
{
    public class CuratorTests
    {
        static readonly Dictionary<string, string> Solutions = new Dictionary<string, string>
        {
            ["T1"] = "a>0.1 b>0.2 c>0.3",
            ["T2"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>store",
            ["T3"] = "a>0.1 b>0.2 c>0.3 d>flag",
            ["M1"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>store f>store",
            ["M2"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store",
            ["M3"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>flag g>store h>store",
            ["E1"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>0.6 g>flag h>flag i>store j>store",
            ["E2"] = "a>0.1 b>0.2 c>0.3 d>0.4 e>0.5 f>1.1 g>1.3 h>1.2 i>1.4 j>1.5 k>flag l>flag m>store n>store",
        };

        static List<CuratorRequest> Requests() => Curator.Parse(Resources.Load<TextAsset>("Halls/curator_egypt").text);

        /// <summary>Plays one case like Game.Act does for the save: bounty and counters on flags, perfect count, display.</summary>
        static void Play(CaseDef c, SaveData s)
        {
            var st = CaseState.Start();
            foreach (var step in Solutions[c.Id].Split(' '))
            {
                var p = step.Split('>');
                ActionResult r = p[1] == "store" ? CaseRules.TryAction(c, st, p[0], ActionKind.Store)
                               : p[1] == "flag" ? CaseRules.TryAction(c, st, p[0], ActionKind.Flag)
                               : CaseRules.TryAction(c, st, p[0], ActionKind.Place, int.Parse(p[1].Split('.')[0]), p[1].Split('.')[1]);
                st = r.State;
                if (p[1] == "flag") { s.coins += Balance.ForgeryBounty; s.forgeriesCaught++; }
            }
            int q = CaseRules.Quality(st);
            s.cases[c.Id] = new CaseRecord { done = true, quality = q };
            if (q == 3) s.perfectCases++;
            s.displayed.Add(c.Id);
        }

        [Test] public void HallI_CompletesAllThreeRequests_InOrder_EachPaidOnce()
        {
            var all = Requests();
            Assert.AreEqual(3, all.Count);
            var cases = TestCases.Catalog().ToDictionary(id => id, TestCases.Load);
            var s = SaveCodec.Fresh();
            var paidAt = new Dictionary<string, string>();
            foreach (var id in TestCases.Catalog().Where(id => cases[id].Hall == 1))   // the Egypt requests: Hall I only
            {
                Play(cases[id], s);
                long before = s.coins;
                foreach (var req in Curator.Claim(all, s, cases))
                {
                    Assert.IsFalse(paidAt.ContainsKey(req.id), req.id + " was paid twice");
                    paidAt[req.id] = id;
                }
                Assert.AreEqual(before + all.Where(r => paidAt.TryGetValue(r.id, out var at) && at == id).Sum(r => r.coins), s.coins,
                    "coins after " + id + " should only grow by the requests paid there");
                Assert.IsEmpty(Curator.Claim(all, s, cases), "a second claim after " + id + " must pay nothing");
            }
            CollectionAssert.AreEqual(all.Select(r => r.id), paidAt.Keys, "requests must complete in file order");
            Assert.IsNull(Curator.Current(all, s), "after the third request the card disappears");
            Assert.AreEqual("T3", paidAt["egypt_nk3"], "three New Kingdom displays: T1, T2, T3");
            Assert.AreEqual("M2", paidAt["egypt_fakes2"], "second forgery is caught in M2");
        }

        [Test] public void FinishedHall_WithoutFlags_RetiresTheStuckRequest()
        {
            var all = Requests();
            var cases = TestCases.Catalog().ToDictionary(id => id, TestCases.Load);
            var s = SaveCodec.Fresh();
            foreach (var id in cases.Keys) { s.cases[id] = new CaseRecord { done = true, quality = 1 }; s.displayed.Add(id); }
            s.curatorIndex = 1;                    // "catch 2 forgeries", none flagged
            long coins = s.coins;
            Assert.IsEmpty(Curator.Claim(all, s, cases));
            Assert.IsNull(Curator.Current(all, s), "the impossible request must not stay on screen");
            Assert.AreEqual(coins, s.coins, "a retired request pays nothing");
        }

        [Test] public void ArtifactStillWaiting_KeepsTheRequestOpen()
        {
            var all = Requests();
            var cases = TestCases.Catalog().ToDictionary(id => id, TestCases.Load);
            var s = SaveCodec.Fresh();
            foreach (var id in cases.Keys) s.cases[id] = new CaseRecord { done = true, quality = 1 };
            s.waiting.Add("T1");                   // T1..T3 still to display: "3 New Kingdom" can still be met
            Curator.Claim(all, s, cases);
            Assert.AreEqual(0, s.curatorIndex);
        }

        [Test] public void Claim_IsCappedAtMaxRating()
        {
            var all = Requests();
            var s = SaveCodec.Fresh();
            s.rating = Balance.MaxRating; s.forgeriesCaught = 99; s.perfectCases = 99;
            s.curatorIndex = 1;
            Curator.Claim(all, s, new Dictionary<string, CaseDef>());
            Assert.AreEqual(Balance.MaxRating, s.rating, 1e-5);
            Assert.AreEqual(3, s.curatorIndex);
        }
    }
}
