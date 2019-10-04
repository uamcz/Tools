using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.IO;
using System.Windows;
using System.Globalization;

namespace UAM.Tools
{
    partial class ImageResizer
    {
        public class CommandLine : CommandLineHelper
        {
            public List<string> Paths = new List<string>();
            public bool SearchRecursively;
            public string SearchFilter = "*.*";
            public string OutputPathMask = "{3}\\{1}.resized{2}";

            public double? Width;
            public double? Height;
            public double? Max;
            public double? Min;

            public BitmapScalingMode ScalingMode = BitmapScalingMode.Unspecified;
            public Stretch Stretch = Stretch.Fill;
            public Brush Background = null;

            public Guid? Encoder;

            public bool ShowHelp;

            protected override bool ParseArgument(string arg, Queue<string> parameters)
            {
                return ParseArgument(this, arg, parameters);
            }
            protected static bool ParseArgument(CommandLine line, string arg, Queue<string> parameters)
            {
                switch (arg)
                {
                    case "?":
                    case "help":
                        line.ShowHelp = true;
                        return true;

                    case "r":
                        line.SearchRecursively = true;
                        return true;

                    case "f":
                        line.SearchFilter = parameters.Dequeue();
                        return true;

                    case "m":
                    case "mode":
                    case "q":
                    case "quality":
                        line.ScalingMode = (BitmapScalingMode)Enum.Parse(typeof(BitmapScalingMode), parameters.Dequeue(), true);
                        return true;

                    case "s":
                    case "stretch":
                        line.Stretch = (Stretch)Enum.Parse(typeof(Stretch), parameters.Dequeue(), true);
                        return true;

                    case "w":
                    case "width":
                        line.Width = double.Parse(parameters.Dequeue(), NumberFormatInfo.CurrentInfo);
                        return true;

                    case "h":
                    case "height":
                        line.Height = double.Parse(parameters.Dequeue(), NumberFormatInfo.CurrentInfo);
                        return true;

                    case "x":
                    case "max":
                        line.Max = double.Parse(parameters.Dequeue(), NumberFormatInfo.CurrentInfo);
                        return true;

                    case "n":
                    case "min":
                        line.Min = double.Parse(parameters.Dequeue(), NumberFormatInfo.CurrentInfo);
                        return true;

                    case "b":
                    case "background":
                        line.Background = (Brush)new BrushConverter().ConvertFrom(parameters.Dequeue());
                        return true;

                    case "o":
                    case "output":
                        line.OutputPathMask = parameters.Dequeue();
                        return true;

                    case "":
                    case null:
                        line.Paths.AddRange(parameters);
                        parameters.Clear();
                        return true;

                    default:
                        parameters.Clear();
                        return true;
                }
            }

            protected override char[] SwitchCharacters
            {
                get
                {
                    return SwitchSlash;
                }
            }

            protected override void WriteHelp(TextWriter writer, string executableName)
            {
                string preface = "Usage: " + executableName + " ";
                string padding = new string(' ', preface.Length);
                writer.WriteLine(preface + "[/w width] [/h height] [/x max] [/n min]");
                writer.WriteLine(padding + "[/m mode] [/s stretch] [/b brush] [/o path]");
                writer.WriteLine(padding + "[/r] [/f filter] [path1 path2 ...]");

                writer.WriteLine(@"
   /w width    Set desired width.
   /h height   Set desired height.
   /x max      Set desired width or height of the longer side.
   /n min      Set desired width or height of the shorter side.
   /m mode     Set scaling mode (Linear, Fant, NearestNeighbor).
   /s stretch  Set stretch mode (Fill, Uniform, UniformToFill).
   /b brush    Background brush (color name or value).
   /o path     Output file path mask, {2}.resized.{3} is the default one.
               The following modifiers are defined:
                {0} - input file path
                {1} - input file name without extension
                {2} - input file extension (including leading dot)
                {3} - input file directory (excluding traling slash)
                {4} - file counter 
   /r          Search all paths recursively.
   /f  filter  Search pattern, *.* is the default one.
   pathN       Path(s) to a file or folder where to resize the images.
");
            }
        }
    }
}
