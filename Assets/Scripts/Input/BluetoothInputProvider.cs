using UnityEngine;
using UAVSimulator.Bluetooth;

namespace UAVSimulator.InputSystem
{
    public sealed class BluetoothInputProvider : IInputProvider
    {
        public readonly BluetoothSppClient client;
        public readonly CalibrationProfile calibration;
        public readonly int[] raw = new int[8];
        public bool HasSignal { get; private set; }
        public int LastSequence { get; private set; }
        public float signalTimeoutSeconds = 0.5f;
        private int previousSequence = -1;
        private float lastFreshTime;
        private float nextReconnectTime;

        public BluetoothInputProvider(BluetoothSppClient client, CalibrationProfile calibration)
        {
            this.client = client;
            this.calibration = calibration;
        }

        public void SetThrottleCentred(bool centred) { }
        public void Restart() { }
        public void NextMode() { }

        public SimulatorChannels Read()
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
                previousSequence = sequence;
                LastSequence = sequence;
                lastFreshTime = Time.realtimeSinceStartup;
                HasSignal = true;
            }
            if (!client.Connected || client.PacketAgeMillis > signalTimeoutSeconds * 1000f ||
                Time.realtimeSinceStartup - lastFreshTime > signalTimeoutSeconds) {
                if (HasSignal) calibration.ResetSmoothing();
                HasSignal = false;
                return new SimulatorChannels();
            }
            return calibration.Apply(raw, Time.unscaledDeltaTime);
        }
    }
}
