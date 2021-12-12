using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Diagnostics;

namespace UAM.Tools
{
    internal static class ConsoleHelper
    {
        /// <summary> 
        /// Safe native functions 
        /// </summary> 
        internal static class SafeNativeMethods
        {
            /// <summary> 
            /// Standard input device.             
            /// </summary> 
            public const int STD_INPUT_HANDLE = -10;
            /// <summary> 
            /// Standard output device. 
            /// </summary> 
            public const int STD_OUTPUT_HANDLE = -11;
            /// <summary> 
            /// Standard error device (usually the output device.) 
            /// </summary>
            public const int STD_ERROR_HANDLE = -12;
            /// <summary> 
            /// White space character for clearing the screen. 
            /// </summary>
            public const char WHITE_SPACE = ' ';
            /// <summary> 
            /// Retrieves a handle for the console standard input, output, or error device. 
            /// </summary> 
            /// <param name="nStdHandle">The standard device of which to retrieve handle for.</param> 
            /// <returns>The handle for the standard device selected. Or an invalid handle if the function failed.</returns> 
            [DllImport("Kernel32.dll")]
            public static extern IntPtr GetStdHandle([param: MarshalAs(UnmanagedType.I4)] int nStdHandle);
            /// <summary> 
            /// Writes a character string to the console buffer starting from the current cursor position. 
            /// </summary> 
            /// <param name="hConsoleOutput">A handle for the opened output device.</param> 
            /// <param name="lpBuffer">The string of which to write.</param> 
            /// <param name="nNumberOfCharsToWrite">Number of characters to write.</param> 
            /// <param name="lpNumberOfCharsWritten">Outputs the number of characters written.</param> 
            /// <param name="lpReserved">Reserved.</param> 
            /// <returns>True if succeeded, otherwise False.</returns>
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool WriteConsole(IntPtr hConsoleOutput, string lpBuffer, [param: MarshalAs(UnmanagedType.U4)] uint nNumberOfCharsToWrite, [param: MarshalAs(UnmanagedType.U4)] [Out] out uint lpNumberOfCharsWritten, [param: MarshalAs(UnmanagedType.U4)] uint lpReserved);

            /// <summary> 
            /// Read a character string from the console buffer starting from the current cursor position. 
            /// </summary> 
            /// <param name="hConsoleInput">A handle for the opened input device.</param> 
            /// <param name="lpBuffer">The string read from the buffer.</param> 
            /// <param name="nNumberOfCharsToRead">The number of characters to read.</param> 
            /// <param name="lpNumberOfCharsRead">Outputs the number of characters read.</param> 
            /// <param name="lpReserved">Reserved.</param> 
            /// <returns>True if succeeded, otherwise False.</returns> 
            [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static extern bool ReadConsole(IntPtr hConsoleInput, StringBuilder lpBuffer, [param: MarshalAs(UnmanagedType.U4)] uint nNumberOfCharsToRead, [param: MarshalAs(UnmanagedType.U4)] [Out] out uint lpNumberOfCharsRead, [param: MarshalAs(UnmanagedType.U4)] uint lpReserved);
        }

        #region Unicode

        public static string ReadUnicodeLine()
        {
            uint read;
            StringBuilder buffer = new StringBuilder(4096);
            SafeNativeMethods.ReadConsole(SafeNativeMethods.GetStdHandle(SafeNativeMethods.STD_INPUT_HANDLE), buffer, (uint)buffer.Capacity, out read, 0);

            return buffer.ToString().Substring(0, (int)read - Environment.NewLine.Length);
        }

        #endregion

        #region Interactive

        public static string InteractiveGetPath(string defaultPath, bool mustExist = true, string pathName = "path")
        {
            while (true)
            {
                string path;

                if (defaultPath == null)
                {
                    path = InteractiveDefaultLine($"Enter {pathName}:", null, true);
                }
                else
                {
                    Console.WriteLine("Current {1} is {0}.", defaultPath, pathName);
                    path = InteractiveDefaultLine("Enter a new one or leave empty to use the current one:", defaultPath, true);
                }
                bool useCurrent;

                while (true)
                {
                    useCurrent = string.IsNullOrWhiteSpace(path) || path == defaultPath;

                    if (useCurrent)
                        path = defaultPath;
                    else
                        path = Path.GetFullPath(Path.Combine(defaultPath, path.Trim('"')));

                    if (!mustExist || Directory.Exists(path) || File.Exists(path))
                        break;

                    Console.Write("This one does not exist. Enter a new one: ");
                    path = ReadUnicodeLine();
                }

                defaultPath = path;
                Console.WriteLine();

                if (useCurrent)
                    return path;
            }
        }
        public static string InteractiveDefaultLine(string line, string def, bool newLine = false)
        {
            if (newLine) Console.WriteLine(line, def);
            else Console.Write(line, def);

            string read = ReadUnicodeLine();
            return string.IsNullOrWhiteSpace(read) ? def : read;
        }
        public static int InteractiveNumericChoice(string question, params string[] answers)
        {
            global::System.Diagnostics.Debug.Assert(answers.Length <= 10);

            Console.WriteLine(question);

            char minChar = answers.Length >= 10 ? '0' : '1';
            char maxChar = (char)((int)minChar + answers.Length);
            int i = 0;
            foreach (string answer in answers)
                Console.WriteLine(" [{0}] {1}", (++i) % 10, answer);

            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.KeyChar >= minChar && key.KeyChar < maxChar)
                {
                    Console.WriteLine();
                    return (int)key.KeyChar - (int)minChar;
                }

                Console.Beep();
            }
        }
        public static bool InteractiveBoolean(string question)
        {
            return InteractiveBoolean(question, "Yes", "No", ConsoleKey.Y, ConsoleKey.N);
        }
        public static bool InteractiveBoolean(string question, string yes, string no, ConsoleKey yesKey, ConsoleKey noKey)
        {
            Console.Write("{0} [{1}/{2}] ", question, yesKey, noKey);
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Y || key.Key == ConsoleKey.Spacebar || key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine(yes);
                    return true;
                }
                else if (key.Key == ConsoleKey.N || key.Key == ConsoleKey.Escape)
                {
                    Console.WriteLine(no);
                    return false;
                }
                else
                    Console.Beep();
            }
        }
        public static T InteractiveNumericEnum<T>(string question) where T : struct
        {

            SortedList<T, string> names = new SortedList<T, string>();
            foreach (var pair in from name in Enum.GetNames(typeof(T))
                                 group name by (T)Enum.Parse(typeof(T), name) into byNames
                                 select new KeyValuePair<T, string>(byNames.Key, string.Join(" = ", byNames)))
                names.Add(pair.Key, pair.Value);

            int index = InteractiveNumericChoice(question, names.Values.ToArray());
            return names.Keys[index];
        }
        public static T InteractiveConvertible<T>(string question, T @default)
        {
            return InteractiveConvertible(question, @default, TypeDescriptor.GetConverter(typeof(T)));
        }
        public static T InteractiveConvertible<T>(string question, T @default, TypeConverter customConverter)
        {
            if (!customConverter.CanConvertFrom(typeof(string)))
                throw new ArgumentException("Type '" + typeof(T) + "' is not convertible from string.");

            return InteractiveParseLine<T>(question, @default, s => (T)customConverter.ConvertFromString(s));
        }
        public static T InteractiveParseLine<T>(string question, T @default, Func<string, T> parse)
        {
            while (true)
            {
                Console.WriteLine(question);
                string read = ReadUnicodeLine();

                if (string.IsNullOrEmpty(read))
                    return @default;

                try { return parse(read); }
                catch (Exception e) { WriteLine(ConsoleColor.Red, e.Message); }
            }
        }

        #endregion

        #region Colors

        private static readonly ConsoleColor OriginalForegroundColor;
        private static readonly ConsoleColor OriginalBackgroundColor;
        static ConsoleHelper()
        {
            OriginalForegroundColor = Console.ForegroundColor;
            OriginalBackgroundColor = Console.BackgroundColor;

            Console.CancelKeyPress += RestoreOriginalColors;            
        }

        private static void RestoreOriginalColors(object sender, ConsoleCancelEventArgs e)
        {
            Console.ForegroundColor = OriginalForegroundColor;
            Console.BackgroundColor = OriginalBackgroundColor;
        }

        public static void Write(ConsoleColor color, string format)
        {
            ConsoleColor currentColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            {
                Console.Write(format);
            }
            Console.ForegroundColor = currentColor;
        }
        public static void Write(ConsoleColor color, string format, params object[] args)
        {
            ConsoleColor currentColor = Console.ForegroundColor;
            Console.ForegroundColor = color;

            try
            {
                Console.Write(format, args);
            }
            finally
            {
                Console.ForegroundColor = currentColor;
            }
        }
        public static void WriteLine(ConsoleColor color, string format)
        {
            ConsoleColor currentColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            {
                Console.WriteLine(format);
            }
            Console.ForegroundColor = currentColor;
        }
        public static void WriteLine(ConsoleColor color, string format, params object[] args)
        {
            ConsoleColor currentColor = Console.ForegroundColor;
            Console.ForegroundColor = color;

            try
            {
                Console.WriteLine(format, args);
            }
            finally
            {
                Console.ForegroundColor = currentColor;
            }
        }
        public static void Write(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string format)
        {
            ConsoleColor currentForegroundColor = Console.ForegroundColor;
            ConsoleColor currentBackgroundColor = Console.BackgroundColor;
            Console.ForegroundColor = foregroundColor;
            Console.BackgroundColor = backgroundColor;
            {
                Console.Write(format);
            }
            Console.ForegroundColor = currentForegroundColor;
            Console.BackgroundColor = currentBackgroundColor;
        }
        public static void Write(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string format, params object[] args)
        {
            ConsoleColor currentForegroundColor = Console.ForegroundColor;
            ConsoleColor currentBackgroundColor = Console.BackgroundColor;
            Console.ForegroundColor = foregroundColor;
            Console.BackgroundColor = backgroundColor;

            try
            {
                Console.Write(format, args);
            }
            finally
            {
                Console.ForegroundColor = currentForegroundColor;
                Console.BackgroundColor = currentBackgroundColor;
            }
        }
        public static void WriteLine(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string format)
        {
            ConsoleColor currentForegroundColor = Console.ForegroundColor;
            ConsoleColor currentBackgroundColor = Console.BackgroundColor;
            Console.ForegroundColor = foregroundColor;
            Console.BackgroundColor = backgroundColor;
            {
                Console.WriteLine(format);
            }
            Console.ForegroundColor = currentForegroundColor;
            Console.BackgroundColor = currentBackgroundColor;
        }
        public static void WriteLine(ConsoleColor foregroundColor, ConsoleColor backgroundColor, string format, params object[] args)
        {
            ConsoleColor currentForegroundColor = Console.ForegroundColor;
            ConsoleColor currentBackgroundColor = Console.BackgroundColor;
            Console.ForegroundColor = foregroundColor;
            Console.BackgroundColor = backgroundColor;

            try
            {
                Console.WriteLine(format, args);
            }
            finally
            {
                Console.ForegroundColor = currentForegroundColor;
                Console.BackgroundColor = currentBackgroundColor;
            }
        }

        #endregion

        public static string GetFileVersion(Assembly assembly)
        {
            FileVersionInfo info = FileVersionInfo.GetVersionInfo(assembly.Location);

            StringBuilder version = new StringBuilder("00.0.0.0".Length);
            version.Append(info.FileMajorPart);
            version.Append('.');
            version.Append(info.FileMinorPart);

            if (info.FileBuildPart != 0 || info.FilePrivatePart != 0)
            {
                version.Append('.');
                version.Append(info.FileBuildPart);

                if (info.FilePrivatePart != 0)
                {
                    version.Append('.');
                    version.Append(info.FilePrivatePart);
                }
            }

            return version.ToString();
        }
    }
}
