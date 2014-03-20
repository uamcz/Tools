using System;
using System.Collections.Generic;
using System.IO;

namespace UAM.Tools
{
    public abstract class CommandLineHelper
    {
        public void Parse(IEnumerable<string> args) 
        {
            bool first = true;
            string sw = null;
            Queue<string> parameters = new Queue<string>();

            foreach (string arg in args)
            {
                if (IsSwitch(arg))
                {
                    if (!first)
                    {
                        while (!ParseArgument(sw, parameters)) ;

                        if (parameters.Count > 0)
                            ParseArgument(null, parameters);
                    }

                    sw = Unescape(arg);
                    parameters.Clear();
                }
                else
                    parameters.Enqueue(Unescape(arg));

                first = false;
            }

            while (!ParseArgument(sw, parameters)) ;

            if (parameters.Count > 0)
                ParseArgument(null, parameters);
        }

        public static T Parse<T>(IEnumerable<string> args) where T : CommandLineHelper, new()
        {
            T commandLine = new T();
            commandLine.Parse(args);
            return commandLine;
        }

        protected virtual bool IsSwitch(string arg)
        {
            if (arg == null || arg.Length < 2)
                return false;

            int switchCharIndex = Array.IndexOf(SwitchCharacters, arg[0]);
            if (switchCharIndex == -1)
                return false;

            return arg[1] != SwitchCharacters[switchCharIndex];
        }

        protected virtual string Unescape(string arg)
        {
            if (string.IsNullOrEmpty(arg))
                return arg;

            if (Array.IndexOf(SwitchCharacters, arg[0]) != -1)
                return arg.Substring(1);

            return arg;
        }

        protected static char[] SwitchSlash = new char[] { '/' };
        protected static char[] SwitchDash = new char[] { '-' };
        protected static char[] SwitchSlashOrDash = new char[] { '/', '-' };
        
        protected virtual char[] SwitchCharacters
        {
            get
            {
                return SwitchSlashOrDash;
            }
        }

        protected abstract bool ParseArgument(string arg, Queue<string> parameters);

        public void WriteHelp(TextWriter writer)
        {
            WriteHelp(writer, Path.GetFileName(System.Environment.GetCommandLineArgs()[0]));
        }
        protected virtual void WriteHelp(TextWriter writer, string executableName)
        { 

        }

        public virtual bool IsValid
        {
            get { return true; }
        }
    }
}
