namespace SliceRush.Gameplay
{
    /// <summary>
    /// Builds a popup's words in a reused array of characters, so putting a score on screen makes no strings. Each method
    /// clears it and writes one popup's text; <see cref="Buffer"/> and <see cref="Length"/> are then handed to the text.
    /// </summary>
    public sealed class PopupText
    {
        /// <summary>Room for the longest popup there is.</summary>
        public const int Capacity = 48;

        private readonly char[] _buffer = new char[Capacity];
        private int _length;

        /// <summary>The characters. Only the first <see cref="Length"/> are the text.</summary>
        public char[] Buffer => _buffer;

        /// <summary>How many characters are the text.</summary>
        public int Length => _length;

        /// <summary>The text as a string. Allocates: only for tests and logs.</summary>
        public override string ToString()
        {
            return new string(_buffer, 0, _length);
        }

        /// <summary>Starts again with nothing written.</summary>
        public PopupText Clear()
        {
            _length = 0;
            return this;
        }

        /// <summary>Writes the points a cut earned, for example +12.</summary>
        public PopupText Points(int points)
        {
            return Clear().Append('+').Append(points);
        }

        /// <summary>Writes a Clean Cut's words.</summary>
        public PopupText CleanCut()
        {
            return Clear().Append("CLEAN CUT");
        }

        /// <summary>Writes a PERFECT EDGE's words. Its points are part of the cut's own points popup.</summary>
        public PopupText PerfectEdge()
        {
            return Clear().Append("PERFECT EDGE");
        }

        /// <summary>Writes a Slice Chain's words with its length and its bonus, for example SLICE CHAIN x5 +8.</summary>
        public PopupText Chain(int count, int bonus)
        {
            Clear().Append("SLICE CHAIN x").Append(count);
            return bonus > 0 ? Append(" +").Append(bonus) : this;
        }

        /// <summary>Writes the streak's new multiplier, for example STREAK x1.5.</summary>
        public PopupText Streak(float multiplier)
        {
            return Clear().Append("STREAK x").AppendDecimal(multiplier);
        }

        /// <summary>Adds a character, if there is room.</summary>
        public PopupText Append(char c)
        {
            if (_length < Capacity)
            {
                _buffer[_length++] = c;
            }

            return this;
        }

        /// <summary>Adds some words, as many as fit.</summary>
        public PopupText Append(string text)
        {
            for (int i = 0; i < text.Length && _length < Capacity; i++)
            {
                _buffer[_length++] = text[i];
            }

            return this;
        }

        /// <summary>Adds a whole number. A negative one gets a minus sign.</summary>
        public PopupText Append(int value)
        {
            if (value < 0)
            {
                Append('-');
            }

            // Counted from the lowest digit up, so int.MinValue needs no special case.
            long magnitude = value < 0 ? -(long)value : value;
            int digits = 1;
            for (long rest = magnitude; rest >= 10; rest /= 10)
            {
                digits++;
            }

            if (_length + digits > Capacity)
            {
                return this;
            }

            for (int i = digits - 1; i >= 0; i--)
            {
                _buffer[_length + i] = (char)('0' + (int)(magnitude % 10));
                magnitude /= 10;
            }

            _length += digits;
            return this;
        }

        /// <summary>Adds a number with up to two decimals and no trailing zeros: 1.5, 2, 2.25.</summary>
        public PopupText AppendDecimal(float value)
        {
            if (value < 0f)
            {
                Append('-');
                value = -value;
            }

            int hundredths = (int)(value * 100f + 0.5f);
            Append(hundredths / 100);
            int fraction = hundredths % 100;
            if (fraction == 0)
            {
                return this;
            }

            Append('.').Append((char)('0' + (fraction / 10)));
            if (fraction % 10 != 0)
            {
                Append((char)('0' + (fraction % 10)));
            }

            return this;
        }
    }
}
