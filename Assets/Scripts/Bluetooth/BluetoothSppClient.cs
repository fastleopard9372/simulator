using System;
using UnityEngine;

namespace UAVSimulator.Bluetooth
{
    // Remote control on an Android phone: a Bluetooth module such as HC-05 that is paired in the Android settings.
    public sealed class BluetoothSppClient : IRcClient
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject bridge;
#endif
        public BluetoothSppClient()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { bridge = new AndroidJavaObject("com.uavsimulator.bluetooth.SppBridge"); }
            catch (Exception e) { Debug.LogError("SPP plugin unavailable: " + e); }
#endif
        }
        public bool Available {
            get {
#if UNITY_ANDROID && !UNITY_EDITOR
                return bridge != null && bridge.Call<bool>("isAvailable");
#else
                return false;
#endif
            }
        }
        public bool Enabled {
            get {
#if UNITY_ANDROID && !UNITY_EDITOR
                return bridge != null && bridge.Call<bool>("isEnabled");
#else
                return false;
#endif
            }
        }
        public bool Connected {
            get {
#if UNITY_ANDROID && !UNITY_EDITOR
                return bridge != null && bridge.Call<bool>("isConnected");
#else
                return false;
#endif
            }
        }
        public string Error {
            get {
#if UNITY_ANDROID && !UNITY_EDITOR
                return bridge == null ? "SPP plugin unavailable" : bridge.Call<string>("getError");
#else
                return "Bluetooth SPP requires Android";
#endif
            }
        }
        public long PacketAgeMillis {
            get {
#if UNITY_ANDROID && !UNITY_EDITOR
                return bridge == null ? long.MaxValue : bridge.Call<long>("getPacketAgeMillis");
#else
                return long.MaxValue;
#endif
            }
        }
        public string Connection { get { return ""; } }
        public string PairedDevices()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return bridge == null ? "" : bridge.Call<string>("pairedDevices");
#else
            return "";
#endif
        }
        public void Connect(string address)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge != null) bridge.Call("connect", address);
#endif
        }
        public void Disconnect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge != null) bridge.Call("disconnect");
#endif
        }
        public void Reconnect()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge != null) bridge.Call("reconnect");
#endif
        }
        public string ConsumePacket()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return bridge == null ? "" : bridge.Call<string>("consumePacket");
#else
            return "";
#endif
        }
        public void Dispose()
        {
            Disconnect();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (bridge != null) bridge.Dispose();
            bridge = null;
#endif
        }
    }
}
