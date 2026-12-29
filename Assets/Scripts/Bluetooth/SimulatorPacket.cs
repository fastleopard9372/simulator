using System;
using System.Globalization;

namespace UAVSimulator.Bluetooth
{
    public static class SimulatorPacket
    {
        public static bool TryParse(string line, int[] channels, out int sequence)
        {
            sequence = 0;
            if (channels == null || channels.Length < 8 || line == null || line.Length > 96 ||
                !line.StartsWith("UAV1,") || !line.EndsWith("\n")) return false;
            int star = line.IndexOf('*');
            if (star != line.Length - 4) return false;
            int checksum = 0;
            for (int i = 0; i < star; i++) {
                if (line[i] < 32 || line[i] > 126) return false;
                checksum ^= (int)line[i];
            }
            int expected;
            if (!int.TryParse(line.Substring(star + 1, 2), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out expected) || expected != checksum) return false;
            string[] fields = line.Substring(0, star).Split(',');
            if (fields.Length != 10 || fields[0] != "UAV1") return false;
            int[] parsed = new int[8];
            for (int i = 1; i < 10; i++) {
                int value;
                string field = fields[i];
                if (field.Length == 0 || field.Length > 5) return false;
                for (int j = 0; j < field.Length; j++)
                    if (field[j] < '0' || field[j] > '9') return false;
                if (!int.TryParse(field, NumberStyles.None, CultureInfo.InvariantCulture, out value) ||
                    value > (i == 1 ? 65535 : 1000)) return false;
                if (i == 1) sequence = value;
                else parsed[i - 2] = value;
            }
            Array.Copy(parsed, channels, 8);
            return true;
        }
    }
}
