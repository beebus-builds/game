package com.apexstudio.formularacer.bluetooth;

import android.bluetooth.BluetoothAdapter;
import android.bluetooth.BluetoothDevice;
import android.bluetooth.BluetoothServerSocket;
import android.bluetooth.BluetoothSocket;
import android.content.Context;
import android.content.Intent;
import android.os.Build;
import android.util.Log;

import com.unity3d.player.UnityPlayer;

import org.json.JSONArray;
import org.json.JSONObject;

import java.io.BufferedReader;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.nio.charset.StandardCharsets;
import java.util.Set;
import java.util.UUID;
import java.util.concurrent.CopyOnWriteArrayList;
import java.util.concurrent.ConcurrentLinkedQueue;

public final class BluetoothDuelBridge {
    private static final String TAG = "FormulaRacerBT";
    private static final String SERVICE_NAME = "Formula Racer Duels";
    private static final UUID SERVICE_UUID = UUID.fromString("6f3c9f10-8c7a-4e2a-9a11-7f2d4c5b6a70");
    private static final CopyOnWriteArrayList<Peer> PEERS = new CopyOnWriteArrayList<>();
    private static final ConcurrentLinkedQueue<String> INBOX = new ConcurrentLinkedQueue<>();
    private static volatile BluetoothServerSocket serverSocket;
    private static volatile BluetoothSocket clientSocket;
    private static volatile boolean running;
    private static volatile String status = "IDLE";
    private static volatile boolean hosting;
    private static volatile String localName = "Racer";

    private BluetoothDuelBridge() {}

    private static BluetoothAdapter adapter() {
        return BluetoothAdapter.getDefaultAdapter();
    }

    public static boolean isSupported() { return adapter() != null; }
    public static boolean isEnabled() {
        BluetoothAdapter a = adapter();
        try { return a != null && a.isEnabled(); } catch (SecurityException e) { return false; }
    }

    public static boolean requestEnable() {
        try {
            BluetoothAdapter a = adapter();
            if (a == null || a.isEnabled()) return a != null;
            Intent intent = new Intent(BluetoothAdapter.ACTION_REQUEST_ENABLE);
            intent.addFlags(Intent.FLAG_ACTIVITY_NEW_TASK);
            UnityPlayer.currentActivity.startActivity(intent);
            return true;
        } catch (Exception e) {
            status = "BLUETOOTH ENABLE REQUEST FAILED";
            return false;
        }
    }

    public static String getPairedDevices() {
        JSONArray result = new JSONArray();
        BluetoothAdapter a = adapter();
        if (a == null) return result.toString();
        try {
            Set<BluetoothDevice> devices = a.getBondedDevices();
            for (BluetoothDevice d : devices) {
                JSONObject item = new JSONObject();
                item.put("name", d.getName() == null ? "Bluetooth device" : d.getName());
                item.put("address", d.getAddress());
                result.put(item);
            }
        } catch (Exception e) {
            Log.w(TAG, "Unable to read paired devices", e);
        }
        return result.toString();
    }

    public static boolean startHost() {
        BluetoothAdapter a = adapter();
        if (a == null) { status = "BLUETOOTH NOT SUPPORTED"; return false; }
        if (!isEnabled()) { status = "ENABLE BLUETOOTH FIRST"; return false; }
        stop();
        running = true;
        hosting = true;
        status = "STARTING HOST";
        try {
            localName = a.getName() == null ? "Host" : a.getName();
        } catch (SecurityException ignored) { localName = "Host"; }

        Thread worker = new Thread(() -> {
            try {
                serverSocket = a.listenUsingRfcommWithServiceRecord(SERVICE_NAME, SERVICE_UUID);
                status = "WAITING FOR RACERS";
                while (running) {
                    BluetoothSocket socket = serverSocket.accept();
                    if (socket != null && running) {\n                        if (PEERS.size() < 9) addPeer(socket, true);\n                        else closeSocket(socket);\n                    }
                }
            } catch (Exception e) {
                if (running) {
                    Log.e(TAG, "Bluetooth host failed", e);
                    status = "HOST ERROR: " + e.getMessage();
                }
            } finally {
                closeServer();
            }
        }, "FormulaRacer-BT-Host");
        worker.setDaemon(true);
        worker.start();
        return true;
    }

    public static boolean connect(String address) {
        BluetoothAdapter a = adapter();
        if (a == null) { status = "BLUETOOTH NOT SUPPORTED"; return false; }
        if (!isEnabled()) { status = "ENABLE BLUETOOTH FIRST"; return false; }
        if (address == null || address.trim().isEmpty()) { status = "SELECT A PAIRED DEVICE"; return false; }
        stop();
        running = true;
        hosting = false;
        status = "CONNECTING";
        Thread worker = new Thread(() -> {
            BluetoothSocket socket = null;
            try {
                BluetoothDevice device = a.getRemoteDevice(address.trim());
                socket = device.createRfcommSocketToServiceRecord(SERVICE_UUID);
                a.cancelDiscovery();
                socket.connect();
                if (running) addPeer(socket, false);
                else closeSocket(socket);
            } catch (Exception e) {
                closeSocket(socket);
                if (running) status = "CONNECTION FAILED: " + e.getMessage();
                Log.w(TAG, "Bluetooth connection failed", e);
            }
        }, "FormulaRacer-BT-Connect");
        worker.setDaemon(true);
        worker.start();
        return true;
    }

    private static void addPeer(BluetoothSocket socket, boolean accepted) {
        try {
            Peer peer = new Peer(socket);
            PEERS.add(peer);
            status = accepted ? "RACER CONNECTED" : "CONNECTED TO HOST";
            peer.start();
        } catch (Exception e) {
            closeSocket(socket);
            Log.w(TAG, "Could not start Bluetooth peer", e);
        }
    }

    public static void send(String message) {
        if (message == null || message.length() > 8192) return;
        for (Peer peer : PEERS) peer.write(message);
    }

    public static String pollMessages() {
        JSONArray messages = new JSONArray();
        String value;
        while ((value = INBOX.poll()) != null) messages.put(value);
        return messages.toString();
    }

    public static String getState() {
        JSONObject value = new JSONObject();
        try {
            value.put("status", status);
            value.put("connected", PEERS.size());
            value.put("hosting", hosting);
            value.put("connectedToHost", !hosting && !PEERS.isEmpty());
            value.put("deviceName", localName);
        } catch (Exception ignored) {}
        return value.toString();
    }

    public static void stop() {
        running = false;
        for (Peer peer : PEERS) peer.close();
        PEERS.clear();
        closeSocket(clientSocket);
        clientSocket = null;
        closeServer();
        status = "DISCONNECTED";
        hosting = false;
        INBOX.clear();
    }

    private static void closeServer() {
        try { if (serverSocket != null) serverSocket.close(); } catch (Exception ignored) {}
        serverSocket = null;
    }

    private static void closeSocket(BluetoothSocket socket) {
        try { if (socket != null) socket.close(); } catch (Exception ignored) {}
    }

    private static final class Peer {
        private final BluetoothSocket socket;
        private volatile OutputStream output;
        private volatile boolean open = true;

        Peer(BluetoothSocket socket) { this.socket = socket; }

        void start() {
            Thread reader = new Thread(() -> {
                try {
                    output = socket.getOutputStream();
                    BufferedReader input = new BufferedReader(
                        new InputStreamReader(socket.getInputStream(), StandardCharsets.UTF_8));
                    String line;
                    while (running && open && (line = input.readLine()) != null) {
                        if (line.length() <= 8192) {\n                            INBOX.offer(line);\n                            if (hosting) {\n                                for (Peer other : PEERS) if (other != this) other.write(line);\n                            }\n                        }
                    }
                } catch (Exception e) {
                    Log.d(TAG, "Peer disconnected", e);
                } finally {
                    close();
                    PEERS.remove(this);
                    if (running && PEERS.isEmpty()) status = hosting ? "WAITING FOR RACERS" : "DISCONNECTED FROM HOST";
                }
            }, "FormulaRacer-BT-Peer");
            reader.setDaemon(true);
            reader.start();
        }

        synchronized void write(String message) {
            try {
                if (open && output != null) {
                    output.write(message.getBytes(StandardCharsets.UTF_8));
                    output.write('\n');
                    output.flush();
                }
            } catch (Exception e) { close(); }
        }

        synchronized void close() {
            open = false;
            closeSocket(socket);
        }
    }
}
