using CgmInfo.Traversal;
using CgmInfo.Utilities;

namespace CgmInfo.Commands.Attributes
{
    [TextToken("PATSIZE")]
    public class PatternSize : Command
    {
        public PatternSize(MetafilePoint height, MetafilePoint width)
            : base(5, 33)
        {
            Height = height;
            Width = width;
        }

        public MetafilePoint Width { get; }
        public MetafilePoint Height { get; }

        public override void Accept<T>(ICommandVisitor<T> visitor, T parameter)
        {
            visitor.AcceptAttributePatternSize(this, parameter);
        }
    }
}
