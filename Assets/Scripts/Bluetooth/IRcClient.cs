using System;

namespace UAVSimulator.Bluetooth
{
    // The connection to the real remote control: BluetoothSppClient on a phone, SerialPortClient on a computer.
    public interface IRcClient : IDisposable
    {
        bool Available { get; }             // this machine can connect to a remote control
        bool Enabled { get; }               // Bluetooth is switched on
        bool Connected { get; }
        string Error { get; }
        string Connection { get; }          // the port that answers; empty when only the list knows the name
        long PacketAgeMillis { get; }       // time since the last good packet
        string PairedDevices();             // one "address|name" line for each remote control
        void Connect(string address);
        void Disconnect();
        void Reconnect();
        string ConsumePacket();             // the newest packet, or an empty text
    }

    public static class RcClient
    {
        public static IRcClient Create(int baud)
        {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            return new SerialPortClient(baud);
#else
            return new BluetoothSppClient();
#endif
        }
    }
}
