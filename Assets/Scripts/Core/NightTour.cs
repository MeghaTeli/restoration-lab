// Assets/Scripts/Core/NightTour.cs
// Hall II stage 3: after dark, start a guided tour at the lantern by the entrance. A small group follows you to a
// few of the artifacts on display; each stop earns tips and seeing them all earns a bonus and a little rating.
// One tour a night, and the tour ends at dawn (you keep the tips earned so far). The rules are here; the walking,
// the group and the lantern are in Presentation/World/TourStation.cs.
using System;
using System.Collections.Generic;

namespace RL.Core
{
    public static class NightTour
    {
        public static bool Available(int displayed) => displayed >= Balance.TourMinDisplayed;

        /// <summary>The artifacts the tour visits: up to TourMaxStops, spread evenly over everything on display
        /// (old favourites and the newest piece alike), always including the newest. Empty if too few are shown.</summary>
        public static List<string> PickStops(IList<string> displayed)
        {
            var stops = new List<string>();
            if (displayed == null || !Available(displayed.Count)) return stops;
            int n = Math.Min(Balance.TourMaxStops, displayed.Count);
            for (int i = 0; i < n; i++)
            {
                // i = n-1 lands on the last (newest) one
                int at = (int)Math.Round((double)(i + 1) * displayed.Count / n) - 1;
                if (!stops.Contains(displayed[at])) stops.Add(displayed[at]);
            }
            return stops;
        }

        /// <summary>Tips for one stop.</summary>
        public static int StopPay => Balance.TourPayPerStop;

        /// <summary>Paid when the tour ends: the bonus only if every stop was seen.</summary>
        public static int EndBonus(int seen, int total) => total > 0 && seen >= total ? Balance.TourFinishBonus : 0;

        public static float EndRating(int seen, int total) => total > 0 && seen >= total ? Balance.TourRating : 0f;
    }
}
