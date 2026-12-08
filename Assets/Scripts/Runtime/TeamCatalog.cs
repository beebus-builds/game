using UnityEngine;

namespace FormulaRacer
{
    /// <summary>Colour scheme for one constructor's car.</summary>
    public struct CarLivery
    {
        public Color Body;
        public Color Nose;
        public Color Sidepod;
        public Color EngineCover;
        public Color Accent;
        public Color Carbon;
        public Color Rim;
    }

    public class TeamInfo
    {
        public string TeamName;
        public string DriverName;
        public int Number;
        public CarLivery Livery;
    }

    /// <summary>The ten fictional constructors that make up the grid.</summary>
    public static class TeamCatalog
    {
        private static Color C(float r, float g, float b)
        {
            return new Color(r, g, b);
        }

        private static TeamInfo Make(string team, string driver, int number,
                                     Color body, Color nose, Color sidepod, Color engine,
                                     Color accent, Color carbon, Color rim)
        {
            return new TeamInfo
            {
                TeamName = team,
                DriverName = driver,
                Number = number,
                Livery = new CarLivery
                {
                    Body = body,
                    Nose = nose,
                    Sidepod = sidepod,
                    EngineCover = engine,
                    Accent = accent,
                    Carbon = carbon,
                    Rim = rim
                }
            };
        }

        public static readonly TeamInfo[] Teams =
        {
            Make("Rosso Corse", "V. ROSSI", 7,
                 C(0.80f, 0.04f, 0.05f), C(0.80f, 0.04f, 0.05f), C(0.80f, 0.04f, 0.05f),
                 C(0.92f, 0.90f, 0.86f), C(0.95f, 0.95f, 0.95f), C(0.08f, 0.08f, 0.09f),
                 C(0.62f, 0.50f, 0.22f)),

            Make("Silver Arrow", "M. SCHMIDT", 3,
                 C(0.72f, 0.75f, 0.78f), C(0.02f, 0.55f, 0.52f), C(0.72f, 0.75f, 0.78f),
                 C(0.02f, 0.55f, 0.52f), C(0.95f, 0.97f, 0.98f), C(0.10f, 0.11f, 0.12f),
                 C(0.70f, 0.72f, 0.75f)),

            Make("Bluewing", "L. DUBOIS", 16,
                 C(0.03f, 0.07f, 0.25f), C(0.95f, 0.78f, 0.05f), C(0.03f, 0.07f, 0.25f),
                 C(0.78f, 0.05f, 0.08f), C(0.90f, 0.12f, 0.12f), C(0.05f, 0.06f, 0.10f),
                 C(0.70f, 0.58f, 0.25f)),

            Make("Papaya GP", "K. TANAKA", 11,
                 C(0.95f, 0.34f, 0.03f), C(0.12f, 0.55f, 0.88f), C(0.95f, 0.34f, 0.03f),
                 C(0.95f, 0.34f, 0.03f), C(0.20f, 0.60f, 0.95f), C(0.09f, 0.09f, 0.10f),
                 C(0.35f, 0.36f, 0.38f)),

            Make("Emerald Racing", "A. SILVA", 22,
                 C(0.03f, 0.32f, 0.20f), C(0.55f, 0.82f, 0.10f), C(0.03f, 0.32f, 0.20f),
                 C(0.55f, 0.82f, 0.10f), C(0.75f, 0.95f, 0.30f), C(0.06f, 0.07f, 0.07f),
                 C(0.68f, 0.70f, 0.72f)),

            Make("Bleu Racing", "J. O'NEILL", 44,
                 C(0.05f, 0.20f, 0.72f), C(0.95f, 0.30f, 0.60f), C(0.05f, 0.20f, 0.72f),
                 C(0.95f, 0.30f, 0.60f), C(0.98f, 0.55f, 0.75f), C(0.04f, 0.06f, 0.16f),
                 C(0.92f, 0.93f, 0.95f)),

            Make("Grove Motors", "R. MENDES", 63,
                 C(0.18f, 0.52f, 0.90f), C(0.92f, 0.94f, 0.96f), C(0.92f, 0.94f, 0.96f),
                 C(0.18f, 0.52f, 0.90f), C(0.95f, 0.97f, 1.00f), C(0.06f, 0.10f, 0.22f),
                 C(0.75f, 0.77f, 0.80f)),

            Make("Faenza Corse", "S. IVANOV", 10,
                 C(0.90f, 0.91f, 0.92f), C(0.04f, 0.10f, 0.30f), C(0.90f, 0.91f, 0.92f),
                 C(0.04f, 0.10f, 0.30f), C(0.85f, 0.10f, 0.12f), C(0.07f, 0.08f, 0.10f),
                 C(0.30f, 0.31f, 0.34f)),

            Make("Atlas Haas", "T. HARTLEY", 20,
                 C(0.93f, 0.94f, 0.95f), C(0.80f, 0.05f, 0.07f), C(0.93f, 0.94f, 0.95f),
                 C(0.10f, 0.10f, 0.12f), C(0.15f, 0.15f, 0.17f), C(0.08f, 0.08f, 0.09f),
                 C(0.25f, 0.26f, 0.28f)),

            Make("Apex GP", "YOU", 1,
                 C(0.06f, 0.78f, 0.90f), C(0.06f, 0.78f, 0.90f), C(0.93f, 0.95f, 0.97f),
                 C(0.93f, 0.95f, 0.97f), C(0.95f, 0.98f, 1.00f), C(0.04f, 0.08f, 0.18f),
                 C(0.32f, 0.34f, 0.38f))
        };

        /// <summary>Three-round championship calendar.</summary>
        public static readonly string[] ChampionshipTracks = { "Monza", "Spa", "Suzuka" };

        /// <summary>Simulated lobby latency, one entry per grid slot.</summary>
        public static readonly int[] DuelPing = { 18, 24, 31, 27, 46, 37, 22, 58, 29, 12 };
    }
}
