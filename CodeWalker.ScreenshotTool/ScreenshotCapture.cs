using System;
using System.IO;
using SharpDX;
using SharpDX.Direct3D11;
using SharpDX.WIC;

namespace CodeWalker.ScreenshotTool
{
    public static class ScreenshotCapture
    {
        public static void SavePng(Device device, Texture2D backbuffer, string outputPath)
        {
            var desc = backbuffer.Description;
            int width = desc.Width;
            int height = desc.Height;

            using (var staging = new Texture2D(device, new Texture2DDescription
            {
                Width = width,
                Height = height,
                MipLevels = 1,
                ArraySize = 1,
                Format = SharpDX.DXGI.Format.R8G8B8A8_UNorm,
                Usage = ResourceUsage.Staging,
                SampleDescription = new SharpDX.DXGI.SampleDescription(1, 0),
                BindFlags = BindFlags.None,
                CpuAccessFlags = CpuAccessFlags.Read,
                OptionFlags = ResourceOptionFlags.None
            }))
            {
                var context = device.ImmediateContext;
                context.CopyResource(backbuffer, staging);

                DataStream dataStream;
                var dataBox = context.MapSubresource(staging, 0, 0, MapMode.Read, SharpDX.Direct3D11.MapFlags.None, out dataStream);

                try
                {
                    using (var wicFactory = new ImagingFactory())
                    {
                        var dataRect = new DataRectangle
                        {
                            DataPointer = dataStream.DataPointer,
                            Pitch = dataBox.RowPitch
                        };

                        using (var wicBitmap = new SharpDX.WIC.Bitmap(wicFactory, width, height, PixelFormat.Format32bppRGBA, dataRect))
                        {
                            string dir = Path.GetDirectoryName(outputPath);
                            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                                Directory.CreateDirectory(dir);

                            using (var stream = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
                            using (var encoder = new PngBitmapEncoder(wicFactory, stream))
                            using (var frame = new BitmapFrameEncode(encoder))
                            {
                                frame.Initialize();
                                frame.SetSize(width, height);
                                var pixelFormat = PixelFormat.FormatDontCare;
                                frame.SetPixelFormat(ref pixelFormat);
                                frame.WriteSource(wicBitmap);
                                frame.Commit();
                                encoder.Commit();
                            }
                        }
                    }
                }
                finally
                {
                    context.UnmapSubresource(staging, 0);
                }
            }
        }
    }
}
