using System.Text;
using System.Text.RegularExpressions;

namespace PharmaFlow.Api.Helpers;

public static class ConsoleInputHelper
{
    public static string Ask(string label, bool required = true)
    {
        while (true)
        {
            System.Console.Write(label);
            var value = (System.Console.ReadLine() ?? string.Empty).Trim();
            if (!required || value.Length > 0) return value;
            ConsoleDisplayHelper.WriteColored("This field is required.", ConsoleColor.Red);
        }
    }

    public static string ReadValidated(string prompt, Func<string, bool> validator, string errorMessage)
    {
        while (true)
        {
            var value = Ask(prompt, false);
            if (validator(value)) return value;
            ConsoleDisplayHelper.WriteColored(errorMessage, ConsoleColor.Red);
        }
    }

    public static DateOnly ReadRequiredDate(string prompt)
    {
        while (true)
        {
            var value = Ask(prompt);
            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date)) return date;
            ConsoleDisplayHelper.WriteColored("Invalid date. Please enter the date in yyyy-MM-dd format, for example 2026-11-25.", ConsoleColor.Red);
        }
    }

    public static DateOnly? ReadDate(string prompt, bool required)
    {
        while (true)
        {
            var value = Ask(prompt, false);
            if (!required && string.IsNullOrWhiteSpace(value)) return null;
            if (DateOnly.TryParseExact(value, "yyyy-MM-dd", out var date)) return date;
            ConsoleDisplayHelper.WriteColored("Invalid date. Please enter the date in yyyy-MM-dd format, for example 2026-11-25.", ConsoleColor.Red);
        }
    }

    public static TimeOnly ReadTime(string prompt)
    {
        while (true)
        {
            var value = Ask(prompt);
            if (TimeOnly.TryParseExact(value, "HH:mm", out var time)) return time;
            ConsoleDisplayHelper.WriteColored("Invalid time. Please enter time in HH:mm format, for example 09:30 or 16:45.", ConsoleColor.Red);
        }
    }

    public static decimal ReadPositiveDecimal(string prompt)
    {
        while (true)
        {
            var value = Ask(prompt);
            if (decimal.TryParse(value, out var number) && number > 0) return number;
            ConsoleDisplayHelper.WriteColored("Please enter a valid number greater than zero.", ConsoleColor.Red);
        }
    }

    public static int SelectNumber(string prompt, int count, bool allowBack = false)
    {
        while (true)
        {
            var value = Ask(prompt, false);
            if (allowBack && (string.IsNullOrWhiteSpace(value) || value == "0")) return -1;
            if (int.TryParse(value, out var number) && number >= 1 && number <= count) return number - 1;
            ConsoleDisplayHelper.WriteColored($"Please enter a number between 1 and {count}{(allowBack ? " or 0 to go back" : "")}.", ConsoleColor.Red);
        }
    }

    public static bool YesNo(string prompt) =>
        ReadValidated(prompt,
            v => v.Equals("Y", StringComparison.OrdinalIgnoreCase) || v.Equals("N", StringComparison.OrdinalIgnoreCase),
            "Enter Y or N.").Equals("Y", StringComparison.OrdinalIgnoreCase);

    public static bool ValidPassword(string password) =>
        password.Length >= 8 && password.Any(char.IsUpper) && password.Any(char.IsLower) &&
        password.Any(char.IsDigit) && password.Any(ch => !char.IsLetterOrDigit(ch));

    public static string ReadPassword()
    {
        var password = new StringBuilder();
        while (true)
        {
            var key = System.Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                System.Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    System.Console.Write("\b \b");
                }
                continue;
            }
            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                System.Console.Write('*');
            }
        }
    }

    public static bool ValidName(string value) => Regex.IsMatch(value, @"^[A-Za-z][A-Za-z .'-]{1,99}$");
    public static bool ValidEmail(string value) => Regex.IsMatch(value, @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
}
