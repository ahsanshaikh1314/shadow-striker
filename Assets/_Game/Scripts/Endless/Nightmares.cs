namespace ShadowStrike.Endless
{
    /// <summary>
    /// What each rank of Nightmare is called and brings, in few words, for its entrance screen and its place in
    /// the records. The last entry stands for that rank and every one after. What the ranks actually do is in
    /// EndlessRunManager.ApplyTierScaling, RoomFiller and BossGuard.
    /// </summary>
    public static class Nightmares
    {
        public const int Told = 4; // ranks that have something of their own to say

        public static readonly string[] Names = { "REAVERS HUNT", "GATLINGS ARRIVE", "DEMOLISHERS ARRIVE", "NO MERCY" };

        private static readonly string[] Brings =
        {
            "Red samurai dash twice\nEvery room has a champion\nBosses start enraged",
            "Gunners fire five shots at once\nTwo champions in every room\nDashes come in chains",
            "Bombs come three at a time\nBosses trap you in rings\nEnemy shots fly faster",
            "Even more bombs\nEven longer dash chains\nNo mercy at all"
        };

        public static string Name(int rank) => Names[Index(rank)];
        public static string About(int rank) => Brings[Index(rank)];
        public static int Index(int rank) => rank < 1 ? 0 : rank > Told ? Told - 1 : rank - 1;

        public static string Roman(int number)
        {
            if (number <= 0) return string.Empty;
            string[] tens = { "", "X", "XX", "XXX", "XL", "L" }, ones = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" };
            return number < 60 ? tens[number / 10] + ones[number % 10] : number.ToString();
        }
    }
}
