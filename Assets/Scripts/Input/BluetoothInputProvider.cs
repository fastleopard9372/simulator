using UnityEngine;
using UAVSimulator.Bluetooth;

namespace UAVSimulator.InputSystem
{
    // Turns the packets of the real remote control into stick positions. RcLink reads the packets.
    public sealed class BluetoothInputProvider : IInputProvider
    {
        public readonly CalibrationProfile calibration;
        public readonly int[] raw = new int[8];
        public bool HasSignal { get; private set; }
        public int LastSequence { get; private set; }
        public int Packets { get; private set; }
        public float signalTimeoutSeconds = 0.5f;
        private IRcClient client;
        private int previousSequence = -1;
        private float lastFreshTime;
        private float nextReconnectTime;

        public BluetoothInputProvider(CalibrationProfile calibration) { this.calibration = calibration; }

        public void Use(IRcClient connection) { client = connection; HasSignal = false; }

        public void SetThrottleCentred(bool centred) { }
        public void Restart() { }
        public void NextMode() { }

        // Takes the newest packet. Called once in each frame.
        public void Poll()
        {
            if (client.Connected && client.PacketAgeMillis > 2000 &&
                Time.realtimeSinceStartup >= nextReconnectTime) {
                nextReconnectTime = Time.realtimeSinceStartup + 3f;
                client.Reconnect();
            }
            string packet = client.ConsumePacket();
            int sequence;
            if (packet.Length != 0 && SimulatorPacket.TryParse(packet, raw, out sequence) &&
                sequence != previousSequence) {
                // The numbers of the packets show how many were sent, also when several arrived in one frame.
                int step = previousSequence < 0 ? 1 : (sequence - previousSequence) & 0xffff;
                Packets += step < 20 ? step : 1;
                previousSequence = sequence;
                LastSequence = sequence;
                lastFreshTime = Time.realtimeSinceStartup;
                HasSignal = true;
            }
            if (!client.Connected || client.PacketAgeMillis > signalTimeoutSeconds * 1000f ||
                Time.realtimeSinceStartup - lastFreshTime > signalTimeoutSeconds) {
                if (HasSignal) calibration.ResetSmoothing();
                HasSignal = false;
            }
        }

        public SimulatorChannels Read()
        {
            return HasSignal ? calibration.Apply(raw, Time.unscaledDeltaTime) : new SimulatorChannels();
        }
    }
}
