using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace FormulaRacer
{
    /// <summary>
    /// Relay-backed connection layer for ten-player Online Duels.
    /// This owns session connectivity only; race-car replication is handled by
    /// the online race simulation layer and must not be confused with a local AI race.
    /// </summary>
    public sealed class OnlineDuelSession : MonoBehaviour
    {
        public const int MaxPlayers = 10;
        public static OnlineDuelSession Instance { get; private set; }

        public event Action<string> StatusChanged;
        public event Action<int> PlayerCountChanged;

        public string JoinCode { get; private set; } = "";
        public string Status { get; private set; } = "OFFLINE";
        public bool IsHost { get; private set; }
        public bool IsConnected { get; private set; }
        public int ConnectedPlayers { get; private set; }

        private NetworkManager _networkManager;
        private bool _busy;

        public static OnlineDuelSession EnsureExists()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("OnlineDuelSession");
            return go.AddComponent<OnlineDuelSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            CreateNetworkManager();
        }

        private void CreateNetworkManager()
        {
            _networkManager = GetComponent<NetworkManager>();
            if (_networkManager == null) _networkManager = gameObject.AddComponent<NetworkManager>();

            var transport = GetComponent<UnityTransport>();
            if (transport == null) transport = gameObject.AddComponent<UnityTransport>();

            _networkManager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                MaxConnectedClients = MaxPlayers - 1,
                ConnectionApproval = true,
                TickRate = 30
            };
            _networkManager.ConnectionApprovalCallback = ApproveConnection;
            _networkManager.OnClientConnectedCallback += OnClientConnected;
            _networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            bool roomOpen = _networkManager.ConnectedClientsIds.Count < MaxPlayers;
            response.Approved = roomOpen;
            response.CreatePlayerObject = false;
            response.Pending = false;
            response.Reason = roomOpen ? "" : "This race already has 10 players.";
        }

        public async Task<bool> CreateRoomAsync()
        {
            if (_busy || IsConnected) return false;
            _busy = true;
            SetStatus("CONNECTING TO UNITY SERVICES...");
            try
            {
                await InitializeServicesAsync();
                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(MaxPlayers - 1);
                JoinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

                var transport = _networkManager.GetComponent<UnityTransport>();
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));
                if (!_networkManager.StartHost())
                    throw new InvalidOperationException("The network host could not be started.");

                IsHost = true;
                IsConnected = true;
                RefreshPlayerCount();
                SetStatus("ROOM READY");
                return true;
            }
            catch (Exception ex)
            {
                SetStatus("HOST FAILED: " + ex.Message);
                JoinCode = "";
                return false;
            }
            finally
            {
                _busy = false;
            }
        }

        public async Task<bool> JoinRoomAsync(string joinCode)
        {
            if (_busy || IsConnected) return false;
            string code = (joinCode ?? "").Trim().ToUpperInvariant();
            if (code.Length < 4)
            {
                SetStatus("ENTER A VALID ROOM CODE.");
                return false;
            }

            _busy = true;
            SetStatus("JOINING ROOM...");
            try
            {
                await InitializeServicesAsync();
                JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(code);
                var transport = _networkManager.GetComponent<UnityTransport>();
                transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));
                if (!_networkManager.StartClient())
                    throw new InvalidOperationException("The network client could not be started.");

                JoinCode = code;
                IsHost = false;
                SetStatus("CONNECTING TO HOST...");
                return true;
            }
            catch (Exception ex)
            {
                SetStatus("JOIN FAILED: " + ex.Message);
                return false;
            }
            finally
            {
                _busy = false;
            }
        }

        private static async Task InitializeServicesAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();

            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        public void LeaveRoom()
        {
            if (_networkManager != null && _networkManager.IsListening)
                _networkManager.Shutdown();

            IsHost = false;
            IsConnected = false;
            JoinCode = "";
            ConnectedPlayers = 0;
            SetStatus("OFFLINE");
            PlayerCountChanged?.Invoke(0);
        }

        private void OnClientConnected(ulong clientId)
        {
            if (_networkManager == null) return;
            IsConnected = true;
            RefreshPlayerCount();
            SetStatus(IsHost ? "ROOM OPEN" : "CONNECTED");
        }

        private void OnClientDisconnected(ulong clientId)
        {
            RefreshPlayerCount();
            if (clientId == _networkManager.LocalClientId && !_networkManager.IsHost)
            {
                IsConnected = false;
                SetStatus("DISCONNECTED FROM HOST");
            }
            else
            {
                SetStatus("PLAYER LEFT");
            }
        }

        private void RefreshPlayerCount()
        {
            ConnectedPlayers = _networkManager != null && _networkManager.IsListening
                ? _networkManager.ConnectedClientsIds.Count : 0;
            PlayerCountChanged?.Invoke(ConnectedPlayers);
        }

        private void SetStatus(string value)
        {
            Status = value;
            StatusChanged?.Invoke(value);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            if (_networkManager != null)
            {
                _networkManager.OnClientConnectedCallback -= OnClientConnected;
                _networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
                if (_networkManager.IsListening) _networkManager.Shutdown();
            }
            Instance = null;
        }
    }
}
