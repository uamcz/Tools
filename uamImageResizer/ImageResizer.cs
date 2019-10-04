using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows;
using System.Reflection;

// TODO: kopirovat strukturu, rozmery procentama, nezvestovat mensi, nemenit data, predavat metadata, margin


namespace UAM.Tools
{
    public partial class ImageResizer
    {
        public void Run(CommandLine args)
        {
            if (string.IsNullOrWhiteSpace(args.SearchFilter))
                throw new ArgumentNullException("Valid search filter is required.");

            if (string.IsNullOrWhiteSpace(args.OutputPathMask))
                throw new ArgumentNullException("Valid output path mask is required.");

            if (args.Width == null && args.Height == null && args.Max == null && args.Min == null)
                throw new ArgumentException("Either desired width or height is required.");

            long processedFiles = 0, failedFiles = 0;
            Run(args, args.Paths, ref processedFiles, ref failedFiles);

            OnProgress(" {0} files modified, {1} files failed.", processedFiles, failedFiles);
        }

        private void Run(CommandLine args, IEnumerable<string> paths, ref long processedFiles, ref long failedFiles)
        {
            int counter = 0;
            foreach (string path in paths)
            {
                if (Directory.Exists(path))
                    Run(args, Directory.EnumerateFiles(path, args.SearchFilter, args.SearchRecursively ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly), ref processedFiles, ref failedFiles);

                if (File.Exists(path))
                    try
                    {
                        Run(args, path, ++counter);
                        OnProgress(Path.GetFileName(path) + " done.");
                        ++processedFiles;
                    }
                    catch (Exception e)
                    {
                        ++failedFiles;
                        OnProgress(Path.GetFileName(path) + ":");
                        OnError(e);
                    }

                else if (!Directory.Exists(path))
                    OnWarning(new FileNotFoundException(string.Format("Path '{0}' was not found, skipping.", path), path));
            }
        }

        private static readonly Size InfiniteSize = new Size(double.PositiveInfinity, double.PositiveInfinity);
        private void Run(CommandLine args, string path, int counter)
        {
            BitmapSource source = BitmapFrame.Create(new Uri(path, UriKind.RelativeOrAbsolute), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.None);

            ScaleTransform transform = new ScaleTransform(1.0, 1.0);

            TransformedBitmap transformed = new TransformedBitmap(source, transform);
            RenderOptions.SetBitmapScalingMode(transformed, args.ScalingMode);

            Image image = new Image { Source = source, Stretch = args.Stretch, SnapsToDevicePixels = true };
            if (args.Width.HasValue) image.Width = args.Width.Value;
            if (args.Height.HasValue) image.Height = args.Height.Value;

            if (args.Max.HasValue)
                if (source.Width > source.Height)
                    image.Width = args.Max.Value;
                else
                    image.Height = args.Max.Value;

            if (args.Min.HasValue)
                if (source.Width > source.Height)
                    image.Height = args.Min.Value;
                else
                    image.Width = args.Min.Value;
            
            RenderOptions.SetBitmapScalingMode(image, args.ScalingMode);

            Border border = new Border { Background = args.Background, Child = image };
            border.Measure(InfiniteSize);
            border.Arrange(new Rect(new Point(), image.DesiredSize));                

            RenderTargetBitmap destination = new RenderTargetBitmap((int)Math.Floor(border.DesiredSize.Width), (int)Math.Floor(border.DesiredSize.Height), 96 /*source.DpiX*/, 96 /*source.DpiY*/, PixelFormats.Default);
            destination.Render(border);

            string outputPath = MaskOutputPath(args, path, counter);
            EnsureDirectory(outputPath);

            BitmapEncoder encoder = GetEncoder(args.Encoder, outputPath);
            encoder.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(destination, source.Format, source.Palette, 0.0)));
            using (FileStream file = File.Create(outputPath))
                encoder.Save(file);
        }

        private static void EnsureDirectory(string path)
        {
            string directory = Path.GetDirectoryName(path);
            if (string.IsNullOrWhiteSpace(directory))
                return;

            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);
        }

        private BitmapEncoder GetEncoder(Guid? containerFormat, string outputPath)
        {
            if (containerFormat.HasValue)
                return BitmapEncoder.Create(containerFormat.Value);

            string extension = Path.GetExtension(outputPath);
            switch (extension.ToLowerInvariant())
            {
                case ".bmp":
                case ".dib":
                case ".rle":
                    return new BmpBitmapEncoder();

                case ".gif":
                    return new GifBitmapEncoder();

                case ".jpeg":
                case ".jpg":
                case ".jpe":
                case ".jfif":
                case ".exif":
                    return new JpegBitmapEncoder();

                case ".png":
                    return new PngBitmapEncoder();

                case ".tiff":
                case ".tif":
                    return new TiffBitmapEncoder();

                case ".wmp":
                    return new WmpBitmapEncoder();

                default:
                    throw new NotSupportedException("Image format not supported.");
            }
        }

        private string MaskOutputPath(CommandLine args, string inputPath, int counter)
        {
            return string.Format(args.OutputPathMask,
                inputPath,
                Path.GetFileNameWithoutExtension(inputPath),
                Path.GetExtension(inputPath),
                Path.GetDirectoryName(inputPath),
                counter);
        }


        #region Status Events

        protected virtual void OnWarning(string message, params object[] args)
        {

        }
        protected virtual void OnWarning(Exception warning)
        {
            OnWarning(warning.Message);
        }
        protected virtual void OnError(string message, params object[] args)
        {

        }
        protected virtual void OnError(Exception error)
        {
            throw error;
        }
        protected virtual void OnProgress(string message, params object[] args)
        {

        }

        #endregion
    }
}
