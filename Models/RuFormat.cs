namespace SneakersShopWeb.Models
{
    /// <summary>Русские числительные: 1 пара, 2 пары, 5 пар.</summary>
    public static class RuFormat
    {
        public static string Plural(int n, string one, string few, string many)
        {
            var a = Math.Abs(n) % 10;
            var b = Math.Abs(n) % 100;

            if (a == 1 && b != 11) return one;
            if (a >= 2 && a <= 4 && (b < 12 || b > 14)) return few;
            return many;
        }

        public static string Pairs(int n) => $"{n} {Plural(n, "пара", "пары", "пар")}";
        public static string Positions(int n) => $"{n} {Plural(n, "позиция", "позиции", "позиций")}";
        public static string Orders(int n) => $"{n} {Plural(n, "заказ", "заказа", "заказов")}";
        public static string Models(int n) => $"{n} {Plural(n, "модель", "модели", "моделей")}";
    }
}
