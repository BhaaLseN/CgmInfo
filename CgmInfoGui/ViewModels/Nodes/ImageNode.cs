using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using CgmInfo.Commands.Enums;
using CgmInfo.Utilities;
using CgmInfoGui.ViewModels.Nodes.Sources;
using PdfPixel.Ccitt;

namespace CgmInfoGui.ViewModels.Nodes;

public abstract class ImageNodeBase : NodeBase
{
    protected ImageNodeBase() { }

    private bool _loading;
    private IImage? _image;
    public IImage? Image
    {
        get
        {
            if (NeedsLoading)
                TryLoadImage();

            return _image;
        }
        private set { SetProperty(ref _image, value); }
    }
    private Exception? _loadError;
    public Exception? LoadError
    {
        get { return _loadError; }
        private set { SetProperty(ref _loadError, value); }
    }

    internal Task TryLoadImage()
    {
        _loading = true;
        return Task.Run(LoadImage).ContinueWith(UpdateImage);
    }
    private async Task UpdateImage(Task<IImage> imageSource)
    {
        try
        {
            Image = await imageSource;
        }
        catch (Exception ex)
        {
            LoadError = ex;
        }
        finally
        {
            _loading = false;
            // this is necessary since TryLoadImage is run as fire&forget, and may return an old value
            // before the property is updated (while raising the event, still returning null)
            OnPropertyChanged(nameof(Image));
        }
    }

    public bool NeedsLoading => _image == null && !_loading;

    protected abstract Task<IImage> LoadImage();

    public override string DisplayName => "(Image)";
}
public class ImageNode : ImageNodeBase
{
    private readonly ITileSource _tile;

    public ImageNode(ITileSource tileSource)
    {
        _tile = tileSource ?? throw new ArgumentNullException(nameof(tileSource));
    }

    protected override Task<IImage> LoadImage() => Task.FromResult(LoadImageSync());
    private IImage LoadImageSync()
    {
        if (_tile.CompressionType == 7)
        {
            // JPEG has a straight JFIF chunk in there, we can just throw it at the decoder and be done with it.
            var ms = new MemoryStream(_tile.CompressedCells);
            return new Bitmap(ms);
        }
        else if (_tile.CompressionType == 9)
        {
            // PNG is a little special: the SDR contains bitstreams, one per chunk;
            // we'll have to piece them together (and create a header), otherwise the decoder won't be able to read it.
            var ms = new MemoryStream();

            // PNG header
            ms.Write([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]);
            // other headers from the SDR (usually at least IHDR)
            foreach (var parameter in _tile.Parameters.Elements)
            {
                if (parameter.Type == DataTypeIndex.BitStream && parameter.Values.FirstOrDefault() is byte[] data)
                    ms.Write(data, 0, data.Length);
            }
            // actual payload, IDAT/IEND from the TILE
            byte[] compressedCells = _tile.CompressedCells;
            ms.Write(compressedCells, 0, compressedCells.Length);
            // FIXME: test if there is actually an IEND chunk. some generators omit it.
            ms.Position = 0;

            return new Bitmap(ms);
        }
        else if (_tile.CompressionType == 5) // uncompressed bitmap
        {
            var bitmap = new WriteableBitmap(new PixelSize(_tile.Width, _tile.Height), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
            using (var fb = bitmap.Lock())
            {
                byte[] rows = _tile.CompressedCells;
                if (_tile.IsBlackAndWhite)
                {
                    var (foreground, background) = _tile is BitonalTileSource bitonalTile
                        ? (bitonalTile.Foreground.ToARGB(), bitonalTile.Background.ToARGB())
                        : (_black, _white);

                    for (int y = 0; y < _tile.Height; y++)
                    {
                        int rowOffset = y * _tile.Width / 8;
                        for (int x = 0; x < _tile.Width; x++)
                        {
                            bool isForeground = !rows[rowOffset + (x / 8)].IsBitSet(x % 8);
                            var color = isForeground ? foreground : background;
                            int offset = (y * fb.RowBytes) + (x * 4);

                            Marshal.WriteByte(fb.Address, offset + 0, (byte)color.Red);
                            Marshal.WriteByte(fb.Address, offset + 1, (byte)color.Green);
                            Marshal.WriteByte(fb.Address, offset + 2, (byte)color.Blue);
                            Marshal.WriteByte(fb.Address, offset + 3, (byte)color.Alpha);
                        }
                    }
                }
                else
                {
                    // expand to RGBA
                    byte[] rgba = new byte[rows.Length / 3 * 4];
                    for (int i = 0, j = 0; i < rows.Length; i += 3, j += 4)
                    {
                        rgba[j] = rows[i];
                        rgba[j + 1] = rows[i + 1];
                        rgba[j + 2] = rows[i + 2];
                        rgba[j + 3] = 255;
                    }

                    Marshal.Copy(rgba, startIndex: 0, fb.Address, rgba.Length);
                }
            }

            return bitmap;
        }
        else if (_tile.CompressionType is >= 2 and <= 4)
        {
            // Avalonia (or rather: Skia) has no support for TIFF. We'll just build our own.
            var decoder = new CcittRowDecoder(
                _tile.CompressedCells,
                _tile.Width,
                _tile.Height,
                blackIs1: false,
                k: _tile.CompressionType switch
                {
                    2 => -1, // CCITT Group 4/T6 is a negative number
                    3 => 0, // CCITT Group 3/T4 1-dimensional
                    4 => 1, // CCITT Group 3/T4 2-dimensional with K rows per sync. TODO: is 1 correct?
                    _ => throw new NotSupportedException("Unreachable"),
                },
                endOfLine: false,
                byteAlign: false,
                endOfBlock: false);

            // Rows come out packed to 1 bit per pixel, most significant bit first.
            byte[] rows = new byte[decoder.RowStride * _tile.Height];
            var bitmap = new WriteableBitmap(new PixelSize(_tile.Width, _tile.Height), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
            using (var fb = bitmap.Lock())
            {
                for (int row = 0; row < _tile.Height; row++)
                {
                    if (!decoder.DecodeNextRow(rows.AsSpan(row * decoder.RowStride, decoder.RowStride)))
                        break;
                }
                if (_tile.IsBlackAndWhite)
                {
                    var (foreground, background) = _tile is BitonalTileSource bitonalTile
                        ? (bitonalTile.Foreground.ToARGB(), bitonalTile.Background.ToARGB())
                        : (_black, _white);

                    for (int y = 0; y < _tile.Height; y++)
                    {
                        int rowOffset = y * decoder.RowStride;
                        for (int x = 0; x < _tile.Width; x++)
                        {
                            bool isForeground = !rows[rowOffset + (x / 8)].IsBitSet(x % 8);
                            var color = isForeground ? foreground : background;
                            int offset = (y * fb.RowBytes) + (x * 4);

                            Marshal.WriteByte(fb.Address, offset + 0, (byte)color.Red);
                            Marshal.WriteByte(fb.Address, offset + 1, (byte)color.Green);
                            Marshal.WriteByte(fb.Address, offset + 2, (byte)color.Blue);
                            Marshal.WriteByte(fb.Address, offset + 3, (byte)color.Alpha);
                        }
                    }
                }
                else
                {
                    Marshal.Copy(rows, startIndex: 0, fb.Address, rows.Length);
                }
            }

            return bitmap;
        }

        throw new NotImplementedException($"Decoding of compression type {_tile.CompressionType} is not implemented yet.");
    }

    private static readonly ARGB _black = new() { Alpha = 255, Red = 0, Green = 0, Blue = 0 };
    private static readonly ARGB _white = new() { Alpha = 255, Red = 255, Green = 255, Blue = 255 };
}
public class CombinedImageNode : ImageNodeBase
{
    private readonly int _pathDirectionTileCount;
    private readonly int _lineDirectionTileCount;
    private readonly double _tileWidth;
    private readonly double _tileHeight;
    private readonly double _dpiX;
    private readonly double _dpiY;
    private readonly IEnumerable<NodeBase> _collectionContainingTheImages;

    public CombinedImageNode(int pathDirectionTileCount, int lineDirectionTileCount, double tileWidth, double tileHeight, double dpiX, double dpiY, IEnumerable<NodeBase> collectionContainingTheImages)
    {
        _pathDirectionTileCount = pathDirectionTileCount;
        _lineDirectionTileCount = lineDirectionTileCount;
        _tileWidth = tileWidth;
        _tileHeight = tileHeight;
        _dpiX = dpiX;
        _dpiY = dpiY;
        _collectionContainingTheImages = collectionContainingTheImages;
    }

    protected override Task<IImage> LoadImage()
    {
        var allImageNodes = _collectionContainingTheImages.SelectMany(n => n.Nodes).OfType<ImageNode>().ToArray();
        var nodesThatNeedLoading = allImageNodes.Where(i => i.NeedsLoading && i.LoadError == null).ToArray();
        if (nodesThatNeedLoading.Any())
            Task.WaitAll(nodesThatNeedLoading.Select(n => n.TryLoadImage()).ToArray());

        // TODO: using _dpiX/_dpiY seems incorrect, tiles above tend to be 96 while the values passed in are higher.
        var rtb = new RenderTargetBitmap(new PixelSize(_pathDirectionTileCount * (int)_tileWidth, _lineDirectionTileCount * (int)_tileHeight), new Vector(96, 96));
        using (var dc = rtb.CreateDrawingContext())
        {
            for (int x = 0; x < _pathDirectionTileCount; x++)
            {
                for (int y = 0; y < _lineDirectionTileCount; y++)
                {
                    var tile = allImageNodes[x + y * _pathDirectionTileCount];
                    if (tile.LoadError == null && tile.Image is { } image)
                        dc.DrawImage(image, new Rect(x * _tileWidth, y * _tileHeight, _tileWidth, _tileHeight));
                }
            }
        }

        return Task.FromResult<IImage>(rtb);
    }
}
internal static class Ext
{
    public static bool IsBitSet(this byte b, int bit) => (b & (0b10000000 >> (bit % 8))) != 0;
}
