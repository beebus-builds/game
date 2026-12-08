using System;
using System.Collections.Generic;
using UnityEngine;

namespace FormulaRacer
{
    /// <summary>
    /// Android Bluetooth Classic RFCOMM lobby transport.
    /// Devices must be paired in Android settings before joining by device address.
    /// This is a direct local connection and does not use Unity Relay.
    /// </summary>
    public sealed class BluetoothDuelSession : MonoBehaviour
    {
        [Serializable] public sealed class Device { public string name; public string address; }
        [Serializable] private sealed class DeviceList { public Device[] items; }
        [Serializable] private sealed class StateData
        {
            public string status;
            public int connected;
            public bool hosting;
            public bool connectedToHost;
            public string deviceName;
        }

        public const int MaxPlayers = 10;
        public static BluetoothDuelSession Instance { get; private set; }
        public string Status { get; private set; } = "BLUETOOTH UNAVAILABLE";
        public int ConnectedPeers { get; private set; }
        public bool IsHosting { get; private set; }
        public bool IsConnected { get; private set; }
        public IReadOnlyList<Device> PairedDevices => _devices;
        public event Action<string> MessageReceived;

        private readonly List<Device> _devices = new List<Device>();
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaClass _bridge;
#endif
        private float _nextPoll;
        private bool _permissionRequested;

        public static BluetoothDuelSession EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("BluetoothDuelSession");
            return go.AddComponent<BluetoothDuelSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
#if UNITY_ANDROID && !UNITY_EDITOR
            try { _bridge = new AndroidJavaClass("com.apexstudio.formularacer.bluetooth.BluetoothDuelBridge"); }
            catch (Exception e) { Status = "BLUETOOTH PLUGIN ERROR: " + e.Message; }
#else
            Status = "BLUETOOTH DUELS REQUIRE AN ANDROID BUILD";
#endif
        }

        public bool IsSupported
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try { return _bridge != null && _bridge.CallStatic<bool>("isSupported"); }
                catch { return false; }
#else
                return false;
#endif
            }
        }

        public void RequestEnable()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!HasRuntimePermissions())
            {
                RequestRuntimePermissions();
                return;
            }
            try { _bridge.CallStatic<bool>("requestEnable"); }
            catch (Exception e) { Status = "ENABLE FAILED: " + e.Message; }
#else
            Status = "BUILD THIS GAME FOR ANDROID TO USE BLUETOOTH";
#endif
        }

        private bool HasRuntimePermissions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT") >= 31)
                return UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_CONNECT")
                    && UnityEngine.Android.Permission.HasUserAuthorizedPermission("android.permission.BLUETOOTH_SCAN");
            return true;
#else
            return false;
#endif
        }

        private void RequestRuntimePermissions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            _permissionRequested = true;
            UnityEngine.Android.Permission.RequestUserPermission("android.permission.BLUETOOTH_CONNECT");
            UnityEngine.Android.Permission.RequestUserPermission("android.permission.BLUETOOTH_SCAN");
#endif
        }

        public void RefreshPairedDevices()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!HasRuntimePermissions()) { RequestRuntimePermissions(); Status = "ALLOW NEARBY DEVICES PERMISSION"; return; }
            try
            {
                string json = _bridge.CallStatic<string>("getPairedDevices");
                DeviceList parsed = JsonUtility.FromJson<DeviceList>("{\"items\":" + json + "}");
                _devices.Clear();
                if (parsed != null && parsed.items != null) _devices.AddRange(parsed.items);
                Status = _devices.Count == 0 ? "PAIR PHONES IN ANDROID SETTINGS FIRST" : "SELECT A PAIRED DEVICE";
            }
            catch (Exception e) { Status = "DEVICE LIST FAILED: " + e.Message; }
#endif
        }

        public void StartHost()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!HasRuntimePermissions()) { RequestRuntimePermissions(); Status = "ALLOW NEARBY DEVICES PERMISSION"; return; }
            try
            {
                if (!_bridge.CallStatic<bool>("isEnabled")) { RequestEnable(); Status = "ENABLE BLUETOOTH"; return; }
                bool started = _bridge.CallStatic<bool>("startHost");
                if (!started) Status = "COULD NOT START BLUETOOTH HOST";
                else Status = "STARTING BLUETOOTH HOST";
            }
            catch (Exception e) { Status = "HOST FAILED: " + e.Message; }
#else
            Status = "ANDROID ONLY";
#endif
        }

        public void JoinDevice(string address)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!HasRuntimePermissions()) { RequestRuntimePermissions(); Status = "ALLOW NEARBY DEVICES PERMISSION"; return; }
            try
            {
                if (!_bridge.CallStatic<bool>("isEnabled")) { RequestEnable(); Status = "ENABLE BLUETOOTH"; return; }
                if (!_bridge.CallStatic<bool>("connect", address)) Status = "COULD NOT CONNECT";
                else Status = "CONNECTING TO " + address;
            }
            catch (Exception e) { Status = "JOIN FAILED: " + e.Message; }
#else
            Status = "ANDROID ONLY";
#endif
        }

        public void SendMessage(string payload)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsConnected && !string.IsNullOrEmpty(payload))
                _bridge.CallStatic("send", payload);
#endif
        }

        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_bridge == null || Time.unscaledTime < _nextPoll) return;
            _nextPoll = Time.unscaledTime + 0.1f;
            try
            {
                StateData state = JsonUtility.FromJson<StateData>(_bridge.CallStatic<string>("getState"));
                if (state != null)
                {
                    Status = state.status;
                    ConnectedPeers = state.connected;
                    IsHosting = state.hosting;
                    IsConnected = IsHosting ? ConnectedPeers > 0 : state.connectedToHost;
                }
                string messages = _bridge.CallStatic<string>("pollMessages");
                MessageEnvelope envelope = JsonUtility.FromJson<MessageEnvelope>("{\"items\":" + messages + "}");
                if (envelope != null && envelope.items != null)
                    foreach (string message in envelope.items) MessageReceived?.Invoke(message);
            }
            catch (Exception e) { Status = "BLUETOOTH ERROR: " + e.Message; }
#endif
        }

        [Serializable] private sealed class MessageEnvelope { public string[] items; }

        public void LeaveRoom()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { if (_bridge != null) _bridge.CallStatic("stop"); } catch { }
#endif
            ConnectedPeers = 0;
            IsConnected = false;
            IsHosting = false;
            Status = "DISCONNECTED";
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            LeaveRoom();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (_bridge != null) _bridge.Dispose();
#endif
            Instance = null;
        }
    }
}
