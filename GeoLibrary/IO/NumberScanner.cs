using System;
using System.Globalization;

namespace GeoLibrary.IO
{
    /// <summary>
    /// Shared culture-invariant number scanning for the text formats
    /// </summary>
    internal static class NumberScanner
    {
        /// <summary>
        /// Limit for nested structures, so that hostile input can't overflow the stack
        /// </summary>
        public const int MaxDepth = 128;

        public static bool IsNumberChar(char ch)
        {
            return (uint)(ch - '0') <= 9 || ch == '.' || ch == '-' || ch == '+' || ch == 'e' || ch == 'E';
        }

        /// <summary>
        /// Read a number starting at the position, and move the position to the first character after it
        /// </summary>
        public static double ReadDouble(string text, ref int position)
        {
            var start = position;
            var style = NumberStyles.None;
            // work on a local, writing through the reference for each character is slow
            var end = start;
            for (; end < text.Length; end++)
            {
                var ch = text[end];
                if ((uint)(ch - '0') <= 9)
                    continue;

                if (ch == '.')
                    style |= NumberStyles.AllowDecimalPoint;
                else if (ch == '-' || ch == '+')
                    style |= NumberStyles.AllowLeadingSign;
                else if (ch == 'e' || ch == 'E')
                    style |= NumberStyles.AllowExponent;
                else
                    break;
            }

            position = end;
#if NETSTANDARD2_0
            var number = text.Substring(start, end - start);
#else
            var number = text.AsSpan(start, end - start);
#endif
            if (double.TryParse(number, style, CultureInfo.InvariantCulture, out var result) == false)
                throw new ArgumentException($"Invalid number at position {start}");

            return result;
        }

        /// <summary>
        /// Format with the shortest text which can be parsed back to the same value on all runtimes
        /// </summary>
        public static string Format(double number)
        {
            return number.ToString("R", CultureInfo.InvariantCulture);
        }
    }
}
