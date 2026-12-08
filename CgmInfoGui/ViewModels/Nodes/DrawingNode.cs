using System.Threading.Tasks;
using Avalonia.Media;

namespace CgmInfoGui.ViewModels.Nodes;

public class DrawingNode : ImageNodeBase
{
    private readonly IImage _image;

    public DrawingNode(DrawingImage drawingImage)
    {
        _image = drawingImage;
    }

    protected override Task<IImage> LoadImage() => Task.FromResult(_image);
}
