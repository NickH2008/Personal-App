namespace TodoApp
{
    // Alle teksten van de meldingen. Pas ze hier gerust aan of voeg er extra regels bij toe.
    public static class NotificationTexts
    {
        // 1/3 van de tijd is voorbij (2/3 over).
        public static readonly string[] TwoThirdsLeft =
        {
            "Hey buddy, 1/3de van je tijd is al weg... Vergeet mij niet PLEASEEE",
            "Kleine reminder: Tijd bestaat. Misschien tijd om eraan te beginnen????",
            "Je hebt nog maar 2/3de van je tijd over. Jij kan dit."
        };

        // 2/3 van de tijd is voorbij (1/3 over).
        public static readonly string[] OneThirdLeft =
        {
            "Joehoe, nu begint het wel krap te worden.",
            "CLOCK'S TICKING",
            "Vergeet mij niet, 1/3de tijd over."
        };

        // Een dag voor de deadline.
        public static readonly string[] DayBefore =
        {
            "YOU'RE COOKED BUDDYYYY",
            "Go Go Go Go Go Go Go Go Go Go Go",
            "Heyyyy, geen zorgen. Je hebt nog de hele dag om dit af te maken :)"
        };

        // Zeldzaam: komt gemiddeld 1 op de 10 keer in plaats van de gewone dagmelding.
        public static readonly string[] DayBeforeRare =
        {
            "RAHHHHHHHHHHHHHHHHH NIGHTMARE NIGHTMARE NIGHTMARE"
        };

        // Een uur voor de deadline.
        public static readonly string[] HourBefore =
        {
            "Vergeet dit niet in te leveren"
        };

        // kind: 1 = 2/3 over, 2 = 1/3 over, 3 = dag ervoor, 4 = uur ervoor.
        public static string Pick(int kind, Random rng) => kind switch
        {
            1 => Choose(TwoThirdsLeft, rng),
            2 => Choose(OneThirdLeft, rng),
            3 => rng.Next(10) == 0 ? Choose(DayBeforeRare, rng) : Choose(DayBefore, rng),
            _ => Choose(HourBefore, rng)
        };

        private static string Choose(string[] list, Random rng) => list[rng.Next(list.Length)];
    }
}
