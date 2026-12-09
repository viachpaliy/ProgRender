using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace ProgRender.Avalonia3D.Media3D
{
    internal static class ParseHelper
    {
        private static readonly char[] Separators = { ',', ' ', '\t', '\r', '\n', ';' };

        public static List<double> ParseDoubleList(string? s)
        {
            var result = new List<double>();
            if (string.IsNullOrWhiteSpace(s))
                return result;
            foreach (var token in s!.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
                result.Add(double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture));
            return result;
        }

        public static double[] ParseDoubles(string s, int count, string typeName)
        {
            var list = ParseDoubleList(s);
            if (list.Count != count)
                throw new FormatException($"'{s}' is not a valid {typeName}: expected {count} numbers.");
            return list.ToArray();
        }

        public static void EnsureMultiple(List<double> list, int n, string s, string typeName)
        {
            if (list.Count % n != 0)
                throw new FormatException($"'{s}' is not a valid {typeName}: number count must be a multiple of {n}.");
        }
    }

    /// <summary>Базовий конвертер рядка в тип (для XAML).</summary>
    public abstract class StringTypeConverter<T> : TypeConverter
    {
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is string s ? Parse(s) : base.ConvertFrom(context, culture, value);

        protected abstract T Parse(string s);
    }
}
