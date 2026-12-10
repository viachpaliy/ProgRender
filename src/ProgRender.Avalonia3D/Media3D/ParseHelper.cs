using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace ProgRender.Avalonia3D.Media3D
{
    /// <summary>
    /// Provides helpers for parsing lists of numbers from strings.
    /// </summary>
    internal static class ParseHelper
    {
        private static readonly char[] Separators = { ',', ' ', '\t', '\r', '\n', ';' };

        /// <summary>
        /// Parses a list of numbers separated by commas, semicolons or white space.
        /// </summary>
        /// <param name="s">The string to parse.</param>
        /// <returns>The parsed numbers; an empty list if <paramref name="s"/> is empty.</returns>
        /// <exception cref="FormatException">A token is not a valid number.</exception>
        public static List<double> ParseDoubleList(string? s)
        {
            var result = new List<double>();
            if (string.IsNullOrWhiteSpace(s))
                return result;
            foreach (var token in s!.Split(Separators, StringSplitOptions.RemoveEmptyEntries))
                result.Add(double.Parse(token, NumberStyles.Float, CultureInfo.InvariantCulture));
            return result;
        }

        /// <summary>
        /// Parses exactly <paramref name="count"/> numbers.
        /// </summary>
        /// <param name="s">The string to parse.</param>
        /// <param name="count">The expected number of values.</param>
        /// <param name="typeName">The name of the target type, used in the error message.</param>
        /// <returns>The parsed numbers.</returns>
        /// <exception cref="FormatException">
        /// The string does not contain exactly <paramref name="count"/> valid numbers.
        /// </exception>
        public static double[] ParseDoubles(string s, int count, string typeName)
        {
            var list = ParseDoubleList(s);
            if (list.Count != count)
                throw new FormatException($"'{s}' is not a valid {typeName}: expected {count} numbers.");
            return list.ToArray();
        }

        /// <summary>
        /// Ensures that the number of parsed values is a multiple of <paramref name="n"/>.
        /// </summary>
        /// <param name="list">The parsed values.</param>
        /// <param name="n">The required divisor.</param>
        /// <param name="s">The original string, used in the error message.</param>
        /// <param name="typeName">The name of the target type, used in the error message.</param>
        /// <exception cref="FormatException">The count is not a multiple of <paramref name="n"/>.</exception>
        public static void EnsureMultiple(List<double> list, int n, string s, string typeName)
        {
            if (list.Count % n != 0)
                throw new FormatException($"'{s}' is not a valid {typeName}: number count must be a multiple of {n}.");
        }
    }

    /// <summary>
    /// Provides a base class for type converters that create a value from its string
    /// representation, for example, from a XAML attribute.
    /// </summary>
    /// <typeparam name="T">The type produced by the converter.</typeparam>
    public abstract class StringTypeConverter<T> : TypeConverter
    {
        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
            sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
            value is string s ? Parse(s) : base.ConvertFrom(context, culture, value);

        /// <summary>
        /// When overridden in a derived class, converts the specified string to <typeparamref name="T"/>.
        /// </summary>
        /// <param name="s">The string to convert.</param>
        /// <returns>The converted value.</returns>
        protected abstract T Parse(string s);
    }
}
