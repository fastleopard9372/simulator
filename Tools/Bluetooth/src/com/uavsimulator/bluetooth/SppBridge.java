package com.uavsimulator.bluetooth;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothSocket;
import android.os.SystemClock;
import android.util.Log;
import java.io.InputStream;
import java.io.IOException;
import java.util.Set;
import java.util.UUID;

public final class SppBridge {
    private static final String TAG = "UAVSimulatorSPP";
    private static final UUID SPP = UUID.fromString("00001101-0000-1000-8000-00805F9B34FB");
    private final Object lock = new Object();
    private volatile boolean running;
    private volatile boolean connected;
    private volatile boolean autoReconnect = true;
    private volatile String address = "";
    private volatile String error = "";
    private volatile String latestPacket = "";
    private volatile long lastPacketMillis;
    private volatile long connectedSinceMillis;
    private volatile BluetoothSocket socket;
    private volatile int generation;
    private Thread worker;

    public boolean isAvailable() { return BluetoothAdapter.getDefaultAdapter() != null; }
    public boolean isEnabled() {
        BluetoothAdapter adapter = BluetoothAdapter.getDefaultAdapter();
        return adapter != null && adapter.isEnabled();
    }
    public String pairedDevices() {
        BluetoothAdapter adapter = BluetoothAdapter.getDefaultAdapter();
        if (adapter == null || !adapter.isEnabled()) return "";
        StringBuilder result = new StringBuilder();
        try {
            Set<BluetoothDevice> devices = adapter.getBondedDevices();
            for (BluetoothDevice device : devices) {
                if (result.length() != 0) result.append('\n');
                result.append(device.getAddress()).append('|');
                String name = device.getName();
                result.append(name == null ? "Unknown" : name.replace('|', ' ').replace('\n', ' '));
            }
        } catch (SecurityException e) { error = e.toString(); Log.e(TAG, "Pairing access", e); }
        return result.toString();
    }
    public boolean isConnected() { return connected; }
    public String getError() { return error; }
    public long getPacketAgeMillis() {
        long since = lastPacketMillis == 0 ? connectedSinceMillis : lastPacketMillis;
        return since == 0 ? Long.MAX_VALUE : SystemClock.elapsedRealtime() - since;
    }
    public String consumePacket() {
        synchronized (lock) { String packet = latestPacket; latestPacket = ""; return packet; }
    }
    public void setAutoReconnect(boolean enabled) { autoReconnect = enabled; }
    public synchronized void connect(String selectedAddress) {
        disconnect();
        if (selectedAddress == null || !BluetoothAdapter.checkBluetoothAddress(selectedAddress)) {
            error = "Invalid Bluetooth address";
            return;
        }
        address = selectedAddress;
        running = true;
        final int myGeneration = generation;
        worker = new Thread(new Runnable() { public void run() { receiveLoop(myGeneration); } }, "UAV-SPP-receiver");
        worker.start();
    }
    public void reconnect() { connect(address); }
    public synchronized void disconnect() {
        running = false;
        generation++;
        connected = false;
        closeSocket();
        worker = null;
        lastPacketMillis = 0;
        connectedSinceMillis = 0;
        synchronized (lock) { latestPacket = ""; }
    }
    private void closeSocket() {
        BluetoothSocket current = socket;
        socket = null;
        if (current != null) try { current.close(); } catch (IOException ignored) { }
    }
    private void receiveLoop(int myGeneration) {
        while (running && myGeneration == generation) {
            BluetoothSocket candidate = null;
            try {
                BluetoothAdapter adapter = BluetoothAdapter.getDefaultAdapter();
                if (adapter == null || !adapter.isEnabled()) throw new IOException("Bluetooth unavailable or disabled");
                BluetoothDevice device = adapter.getRemoteDevice(address);
                adapter.cancelDiscovery();
                candidate = device.createRfcommSocketToServiceRecord(SPP);
                socket = candidate;
                candidate.connect();
                if (!running || myGeneration != generation) throw new IOException("Connection cancelled");
                connected = true;
                connectedSinceMillis = SystemClock.elapsedRealtime();
                lastPacketMillis = 0;
                error = "";
                InputStream input = candidate.getInputStream();
                StringBuilder line = new StringBuilder(96);
                while (running && myGeneration == generation) {
                    int value = input.read();
                    if (value < 0) throw new IOException("SPP stream closed");
                    if (value == '\n') {
                        line.append('\n');
                        String packet = line.toString();
                        if (UavPacket.isValid(packet)) {
                            synchronized (lock) { latestPacket = packet; }
                            lastPacketMillis = SystemClock.elapsedRealtime();
                        } else Log.w(TAG, "Rejected invalid simulator packet");
                        line.setLength(0);
                    } else if (line.length() < 95) line.append((char)value);
                    else line.setLength(0);
                }
            } catch (Exception e) {
                if (myGeneration == generation) {
                    error = e.toString();
                    Log.e(TAG, "SPP receive error", e);
                }
            } finally {
                if (myGeneration == generation) connected = false;
                if (socket == candidate) socket = null;
                if (candidate != null) try { candidate.close(); } catch (IOException ignored) { }
            }
            if (!running || myGeneration != generation || !autoReconnect) break;
            SystemClock.sleep(1500);
        }
        if (myGeneration == generation) running = false;
    }
}
