using Diz.Core.Interfaces;
using Diz.Core.model;
using ICommentTextProvider = Diz.Core.Interfaces.ICommentTextProvider;

namespace Diz.LogWriter.util;

public interface ILogCreatorDataSource<out TData> :
    IInstructionGettable,
    IReadOnlyByteSource,
    IRomMapProvider,
    ICommentTextProvider,
    IReadOnlyLabels,
    ISnesAddressConverter,
    ISnesIntermediateAddress,
    IRomSize,
    IInOutPointGettable
    where TData : IData
{
    ITemporaryLabelProvider TemporaryLabelProvider { get; }
    TData Data { get; }
}