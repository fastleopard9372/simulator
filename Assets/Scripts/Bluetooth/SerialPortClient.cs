#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace UAVSimulator.Bluetooth
{
    // Remote control on a Windows computer. A paired HC-05 or HC-06 and a USB serial adapter both appear as a port, for example COM5.
    // Unity 5.6 has no serial ports of its own, so this uses Windows directly.
    public sealed class SerialPortClient : IRcClient
    {
        private const uint ReadAccess = 0x80000000, OpenExisting = 3;
        private const int NoPacketLimit = 4000;                             // milliseconds; then the next port is tried
        private static readonly IntPtr Invalid = new IntPtr(-1);

        private readonly int baud;
        private readonly int[] channels = new int[8];
        private readonly object guard = new object();
        private Job job;                                                    // opening a port can take seconds, so an old thread may still be busy
        private volatile bool connected;
        private volatile string error = "", open = "";
        private string packet = "";
        private int lastPacket = Environment.TickCount - 100000;

        private sealed class Job { public volatile bool stop; public string port; }

        public SerialPortClient(int baud) { this.baud = baud < 300 ? 9600 : baud; }

        public bool Available { get { return true; } }
        public bool Enabled { get { return true; } }
        public bool Connected { get { return connected; } }
        public string Error { get { return error; } }
        public string Connection { get { return connected ? open : ""; } }
        public long PacketAgeMillis { get { lock (guard) return unchecked(Environment.TickCount - lastPacket); } }

        // "*" stands for searching all ports.
        public string PairedDevices()
        {
            StringBuilder list = new StringBuilder("*|all ports");
            foreach (string port in Ports()) list.Append('\n').Append(port).Append('|').Append(port);
            return list.ToString();
        }

        public void Connect(string address)
        {
            Disconnect();
            error = "";
            job = new Job();
            job.port = address;
            Thread worker = new Thread(Work);
            worker.IsBackground = true;
            worker.Start(job);
        }

        public void Reconnect() { }                 // the thread does this by itself

        public void Disconnect()
        {
            if (job != null) job.stop = true;
            job = null; connected = false;
        }

        public string ConsumePacket() { lock (guard) { string value = packet; packet = ""; return value; } }
        public void Dispose() { Disconnect(); }

        // ---- the thread that reads ----

        private void Work(object data)
        {
            Job mine = (Job)data;
            while (!mine.stop) {
                List<string> ports = mine.port == "*" || mine.port.Length == 0 ? Ports() : new List<string>(new string[] { mine.port });
                if (ports.Count == 0) error = "No serial port found";
                foreach (string port in ports) { if (mine.stop) return; Read(mine, port, ports.Count > 1); }
                for (int i = 0; i < 10 && !mine.stop; i++) Thread.Sleep(100);
            }
        }

        private void Read(Job mine, string port, bool searching)
        {
            IntPtr file = CreateFile(port.StartsWith("\\\\") ? port : "\\\\.\\" + port, ReadAccess, 0, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
            if (file == Invalid) { if (!mine.stop) error = port + " cannot be opened"; return; }
            try {
                if (!port.StartsWith("\\\\") && !SetUp(file)) { error = port + " is not a serial port"; return; }
                byte[] bytes = new byte[256]; StringBuilder line = new StringBuilder();
                int opened = Environment.TickCount; bool good = false;
                error = "";
                while (!mine.stop) {
                    uint count;
                    if (!ReadFile(file, bytes, (uint)bytes.Length, out count, IntPtr.Zero)) { error = port + " was disconnected"; return; }
                    if (count == 0) Thread.Sleep(5);
                    for (int i = 0; i < count; i++) {
                        line.Append((char)bytes[i]);
                        if (bytes[i] == '\n') { if (!mine.stop && Take(line.ToString())) { open = port; good = connected = true; } line.Length = 0; }
                        else if (line.Length > 96) line.Length = 0;
                    }
                    if (searching && !good && unchecked(Environment.TickCount - opened) > NoPacketLimit) return;
                    if (!searching && !good && unchecked(Environment.TickCount - opened) > NoPacketLimit) error = "No data from " + port;
                    if (good) error = "";
                }
            } finally { CloseHandle(file); if (job == mine) connected = false; }
        }

        private bool Take(string text)
        {
            int sequence;
            if (!SimulatorPacket.TryParse(text, channels, out sequence)) return false;
            lock (guard) { packet = text; lastPacket = Environment.TickCount; }
            return true;
        }

        private bool SetUp(IntPtr file)
        {
            ControlBlock block = new ControlBlock();
            block.length = Marshal.SizeOf(typeof(ControlBlock));
            if (!GetCommState(file, ref block)) return false;
            block.baud = (uint)baud;
            block.flags = 0x1011;                   // binary, DTR and RTS on: some boards only send while these are on
            block.bits = 8; block.parity = 0; block.stopBits = 0;
            Timeouts wait = new Timeouts();
            wait.interval = uint.MaxValue; wait.multiplier = uint.MaxValue; wait.constant = 50;         // returns with the first bytes, or after 50 ms
            return SetCommState(file, ref block) && SetCommTimeouts(file, ref wait);
        }

        private static List<string> Ports()
        {
            const int size = 131072;                // characters
            List<string> ports = new List<string>();
            IntPtr names = Marshal.AllocHGlobal(size * 2);
            try {
                int length = (int)QueryDosDevice(null, names, size);
                foreach (string name in (length > 0 ? Marshal.PtrToStringUni(names, length) : "").Split('\0')) {
                    int number;
                    if (name.StartsWith("COM") && int.TryParse(name.Substring(3), out number)) ports.Add(name);
                }
            } finally { Marshal.FreeHGlobal(names); }
            ports.Sort(delegate(string a, string b) { return int.Parse(a.Substring(3)).CompareTo(int.Parse(b.Substring(3))); });
            return ports;
        }

        // ---- Windows ----

        [StructLayout(LayoutKind.Sequential)]
        private struct ControlBlock
        {
            public int length; public uint baud, flags; public ushort reserved, xonLimit, xoffLimit;
            public byte bits, parity, stopBits, xon, xoff, errorChar, endChar, eventChar; public ushort reserved1;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Timeouts { public uint interval, multiplier, constant, writeMultiplier, writeConstant; }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadFile(IntPtr file, byte[] buffer, uint length, out uint count, IntPtr overlapped);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr file);
        [DllImport("kernel32.dll")]
        private static extern bool GetCommState(IntPtr file, ref ControlBlock block);
        [DllImport("kernel32.dll")]
        private static extern bool SetCommState(IntPtr file, ref ControlBlock block);
        [DllImport("kernel32.dll")]
        private static extern bool SetCommTimeouts(IntPtr file, ref Timeouts timeouts);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern uint QueryDosDevice(string name, IntPtr target, uint length);
    }
}
#endif
