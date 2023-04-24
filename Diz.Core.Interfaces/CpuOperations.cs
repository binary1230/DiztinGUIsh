namespace Diz.Core.Interfaces;

public interface IReadOnlyCpuOperableByteSource : 
    IReadOnlyByteSource,
    IArchitectureGettable,
    IRomByteFlagsGettable
{

}
    
public interface ICpuOperableByteSource : 
    IReadOnlyCpuOperableByteSource, 
    ISteppable,
    IRomByteFlagsSettable
{
}