namespace GearHub.Models
{
    // The booking price rules, in one place.
    // The JavaScript price calculator (Stage 6) uses the same numbers,
    // but THIS is the one the server trusts when it saves a booking.
    public static class Pricing
    {
        public const int MinDays = 1;
        public const int MaxDays = 30;
        public const int DiscountFromDays = 7;      // 7 days or more...
        public const decimal DiscountRate = 0.10m;  // ...get 10% off

        public static decimal CalculateTotal(decimal pricePerDay, int days)
        {
            decimal total = pricePerDay * days;

            if (days >= DiscountFromDays)
            {
                total -= total * DiscountRate;
            }

            return Math.Round(total, 2);
        }

        // Shows a price the same way everywhere, e.g. "1,250 EGP" or "1,250.50 EGP".
        public static string Format(decimal amount) => amount.ToString("#,0.##") + " EGP";
    }
}
