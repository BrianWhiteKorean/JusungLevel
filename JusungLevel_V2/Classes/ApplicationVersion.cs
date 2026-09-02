using System;
using System.Linq;
using System.Reflection;

namespace JusungLevel_V2
{
    internal static class ApplicationVersion
    {
        private static readonly string[] FileVersionParts = GetFileVersionParts();

        public static string DisplayVersion
        {
            get
            {
                string[] topParts = FileVersionParts.Take(3).ToArray();
                if (topParts.Length < 3)
                {
                    return string.Empty;
                }

                return NormalizeDisplayPart(topParts[0], true)
                    + NormalizeDisplayPart(topParts[1], false)
                    + NormalizeDisplayPart(topParts[2], false);
            }
        }

        public static string ApiVersion
        {
            get
            {
                return string.Join("_", FileVersionParts);
            }
        }

        public static string MainFormTitle
        {
            get
            {
                if (string.IsNullOrWhiteSpace(DisplayVersion))
                {
                    return "LevelingControl";
                }

                return "LevelingControl (Ver. " + DisplayVersion + ")";
            }
        }

        private static string[] GetFileVersionParts()
        {
            AssemblyFileVersionAttribute attribute = Assembly.GetExecutingAssembly()
                .GetCustomAttributes(typeof(AssemblyFileVersionAttribute), false)
                .OfType<AssemblyFileVersionAttribute>()
                .FirstOrDefault();

            if (attribute == null || string.IsNullOrWhiteSpace(attribute.Version))
            {
                return new string[0];
            }

            return attribute.Version
                .Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(part => part.Trim())
                .ToArray();
        }

        private static string NormalizeDisplayPart(string value, bool useLastTwoDigits)
        {
            int number;
            if (int.TryParse(value, out number))
            {
                value = number.ToString("00");
            }

            if (useLastTwoDigits && value.Length > 2)
            {
                return value.Substring(value.Length - 2);
            }

            return value.PadLeft(2, '0');
        }
    }
}




