using System;
using System.Collections;
using System.Collections.Generic;

namespace QRCoder
{
    // Trimmed from QRCoder 1.4.3 (MIT License). Only the module matrix used
    // by the in-app QR code renderer is kept.
    public class QRCodeData : IDisposable
    {
        public List<BitArray> ModuleMatrix { get; set; }
        public int Version { get; private set; }

        public QRCodeData(int version)
        {
            Version = version;
            int size = 21 + (version - 1) * 4;
            ModuleMatrix = new List<BitArray>();
            for (int i = 0; i < size; i++) ModuleMatrix.Add(new BitArray(size));
        }

        public void Dispose()
        {
            ModuleMatrix = null;
            Version = 0;
        }
    }
}
