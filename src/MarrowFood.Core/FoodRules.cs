using System;
namespace MarrowFood.Core
{
    public static class FoodRules
    {
        public const int Bites = 3;
        public static double AvatarScale(double scale) => Math.Max(.55, Math.Min(2.2, Check.NonNegative(scale, nameof(scale))));
        public static double MouthRadius(double scale, bool alreadyNear) => (alreadyNear ? .15 : .10) * AvatarScale(scale);
        public static double RemainingMass(double originalKg, int remaining, int total)
        {
            Check.NonNegative(originalKg, nameof(originalKg));
            if (total <= 0 || remaining < 0 || remaining > total) throw new ArgumentOutOfRangeException(nameof(remaining));
            return Math.Max(.01, originalKg * remaining / total);
        }
    }
}