using System;
using UAVSimulator.Bluetooth;

public static class PacketSmoke
{
    private static string Make(string body)
    {
        int crc = 0;
        foreach (char c in body) crc ^= c;
        return body + "*" + crc.ToString("X2") + "\n";
    }
    private static void Check(bool condition)
    {
        if (!condition) throw new Exception("C# packet validation failed");
    }
    public static void Main()
    {
        int[] channels = new int[8];
        int sequence;
        Check(SimulatorPacket.TryParse(Make("UAV1,1,500,500,0,500,0,0,0,0"), channels, out sequence));
        Check(sequence == 1 && channels[0] == 500 && channels[2] == 0);
        Check(!SimulatorPacket.TryParse(Make("UAV1,1,1001,0,0,0,0,0,0,0"), channels, out sequence));
        Check(!SimulatorPacket.TryParse("UAV1,1,500,500,0,500,0,0,0,0*00\n", channels, out sequence));
        Console.WriteLine("C# packet tests passed: 4");
    }
}
