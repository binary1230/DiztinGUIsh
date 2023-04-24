namespace Diz.Core.Interfaces
{
    public interface ILabelService :
        ILabelProvider,
        IReadOnlyLabelProvider
    {
    }

    public interface ILogCreatorDataSource : IReadOnlySnesRom
    {
        ITemporaryLabelProvider TemporaryLabelProvider { get; }
    }
}