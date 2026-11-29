using System;
using System.Globalization;

namespace SortingApp.Services
{
    public static class ValidationService
    {
        private const NumberStyles NUMBER_STYLE =
            NumberStyles.AllowLeadingSign |
            NumberStyles.AllowDecimalPoint |
            NumberStyles.AllowExponent |
            NumberStyles.AllowLeadingWhite |
            NumberStyles.AllowTrailingWhite;

        /// <summary>
        /// Разрешаем и запятую, и точку как десятичный разделитель.
        /// NaN/Infinity запрещены: они ломают сравнения при сортировке.
        /// </summary>
        public static bool TryParseDouble(string input, out double value)
        {
            value = 0;
            if (input == null) return false;

            string normalized = input.Trim().Replace(',', '.');
            if (!double.TryParse(normalized, NUMBER_STYLE,
                    CultureInfo.InvariantCulture, out value))
                return false;

            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                value = 0;
                return false;
            }

            return true;
        }

        public static bool TryParseInt(string input, out int value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(input)) return false;

            // Только цифры и необязательный знак минуса: буквы, запятые и т.п. не проходят.
            string text = input.Trim();
            return int.TryParse(text, NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out value);
        }

        public static double Normalize(double value, bool integerMode)
        {
            return integerMode ? Math.Round(value) : value;
        }

        public static bool IsInteger(double value)
        {
            return Math.Abs(value - Math.Round(value)) < 0.0000001;
        }

        /// <summary>
        /// Фильтр клавиш для ячеек с числами.
        /// Разрешаем цифры, Backspace/Enter и т.п., знак только в начале,
        /// десятичный разделитель только если он разрешён и ещё не введён.
        /// </summary>
        public static bool IsAllowedNumericKey(
            char keyChar,
            string currentText,
            int selectionStart,
            int selectionLength,
            bool allowDecimal)
        {
            if (char.IsControl(keyChar)) return true;
            if (char.IsDigit(keyChar)) return true;

            string text = currentText ?? string.Empty;

            // Убираем выделенный фрагмент — он будет заменён вводимой клавишей.
            if (selectionLength > 0 && selectionStart >= 0 &&
                selectionStart + selectionLength <= text.Length)
            {
                text = text.Remove(selectionStart, selectionLength);
            }

            if (keyChar == '-' || keyChar == '+')
            {
                return selectionStart == 0 &&
                       text.IndexOf('-') < 0 &&
                       text.IndexOf('+') < 0;
            }

            if (keyChar == ',' || keyChar == '.')
            {
                return allowDecimal &&
                       text.IndexOf(',') < 0 &&
                       text.IndexOf('.') < 0;
            }

            return false;
        }

        /// <summary>
        /// Фильтр клавиш для полей «Лимит итераций» — только цифры.
        /// </summary>
        public static bool IsAllowedIntegerKey(char keyChar)
        {
            return char.IsControl(keyChar) || char.IsDigit(keyChar);
        }
    }
}
