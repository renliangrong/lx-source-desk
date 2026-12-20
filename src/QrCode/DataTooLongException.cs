using System;

namespace QRCoder.Exceptions
{
    public class DataTooLongException : Exception
    {
        public DataTooLongException(string eccLevel, string encodingMode, int maxSizeByte)
            : base(string.Format(
                "The given payload exceeds the maximum size of the QR code standard. The maximum size allowed for the chosen parameters (ECC level={0}, EncodingMode={1}) is {2} bytes.",
                eccLevel, encodingMode, maxSizeByte))
        {
        }

        public DataTooLongException(string eccLevel, string encodingMode, int version, int maxSizeByte)
            : base(string.Format(
                "The given payload exceeds the maximum size of the QR code standard. The maximum size allowed for the chosen parameters (ECC level={0}, EncodingMode={1}, FixedVersion={2}) is {3} bytes.",
                eccLevel, encodingMode, version, maxSizeByte))
        {
        }
    }
}
