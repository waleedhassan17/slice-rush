using System;

namespace SliceRush.UI
{
    /// <summary>
    /// Writes a whole number as characters into an array made once. Setting a text from such an array makes less
    /// garbage than formatting a string for every change of a score.
    /// </summary>
    public static class DigitBuffer
    {
        /// <summary>The longest number it writes: ten digits fit every int.</summary>
        public const int Capacity = 10;

        /// <summary>
        /// Writes <paramref name="value"/> in decimal at the start of <paramref name="buffer"/>. A negative number is
        /// written as 0.
        /// </summary>
        /// <param name="value">The number.</param>
        /// <param name="buffer">At least <see cref="Capacity"/> characters long.</param>
        /// <returns>How many characters were written.</returns>
        public static int Write(int value, char[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            if (buffer.Length < Capacity)
            {
                throw new ArgumentException($"The buffer needs room for {Capacity} characters.", nameof(buffer));
            }

            int number = Math.Max(0, value);
            int length = 1;
            for (int rest = number; rest >= 10; rest /= 10)
            {
                length++;
            }

            for (int i = length - 1; i >= 0; i--)
            {
                buffer[i] = (char)('0' + (number % 10));
                number /= 10;
            }

            return length;
        }
    }
}
