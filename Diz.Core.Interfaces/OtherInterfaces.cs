namespace Diz.Core.Interfaces;

public interface ICommentTextProvider
{
    string GetCommentText(int snesAddress);
}

#if DIZ_3_BRANCH
// TODO: need this?
// public interface IByteGraphProvider
// {
//     ByteEntry BuildFlatByteEntryForSnes(int snesAddress);
//     ByteEntry BuildFlatByteEntryForRom(int snesAddress);
// }
#endif