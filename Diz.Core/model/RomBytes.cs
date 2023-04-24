using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using Diz.Core.Interfaces;
using Diz.Core.model;
using Diz.Core.model.snes;

namespace Diz.Core.model;

// public class RomBytes : IRomBytes<RomByte> // REMOVED

public static class RomBytesExtensions
{
    public static byte[] GetRomBytes(this IData @this, int pcOffset, int count)
    {
        var output = new byte[count];
        for (var i = 0; i < output.Length; i++)
            output[i] = (byte)@this.GetRomByte(pcOffset + i);

        return output;
    }
}
