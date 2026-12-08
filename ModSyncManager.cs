using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OPLSkating;

public sealed class ModSyncManager : MonoBehaviour
{
    internal const string PingMessage = "OPLSkating_Ping";
    internal const string PongMessage = "OPLSkating_Pong";
    private CustomMessagingManager manager;
    private NetworkManager session;
    private bool registeredAsServer;
    private bool registeredAsClient;
    private bool mismatch;
    private float pingTimer;

    private void Update()
    {
        if (!Plugin.IsEnabled) return;
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || (!network.IsListening && !network.IsConnectedClient))
        {
            Shutdown();
            return;
        }

        bool server = network.IsServer;
        bool client = network.IsClient;
        if (session != network || manager != network.CustomMessagingManager ||
            registeredAsServer != server || registeredAsClient != client)
        {
            Shutdown();
            session = network;
            manager = network.CustomMessagingManager;
            if (manager == null) return;
            if (server) manager.RegisterNamedMessageHandler(PingMessage, OnPing);
            if (client) manager.RegisterNamedMessageHandler(PongMessage, OnPong);
            registeredAsServer = server;
            registeredAsClient = client;
            Plugin.IsServerModded = server;
        }

        if (!client || !network.IsConnectedClient || server || Plugin.IsServerModded || mismatch) return;
        pingTimer += Time.deltaTime;
        if (pingTimer < 1f || manager == null) return;
        pingTimer = 0f;
        using (var writer = new FastBufferWriter(sizeof(uint), Allocator.Temp))
        {
            writer.WriteValueSafe(Plugin.ModVersionHash);
            manager.SendNamedMessage(PingMessage, NetworkManager.ServerClientId, writer);
        }
    }

    private void OnPing(ulong senderId, FastBufferReader reader)
    {
        if (!Plugin.IsEnabled || session == null || !session.IsServer ||
            !reader.TryBeginRead(sizeof(uint))) return;
        reader.ReadValueSafe(out uint clientVersion);
        using (var writer = new FastBufferWriter(sizeof(uint), Allocator.Temp))
        {
            writer.WriteValueSafe(Plugin.ModVersionHash);
            manager.SendNamedMessage(PongMessage, senderId, writer);
        }
    }

    private void OnPong(ulong senderId, FastBufferReader reader)
    {
        if (!Plugin.IsEnabled || senderId != NetworkManager.ServerClientId ||
            !reader.TryBeginRead(sizeof(uint))) return;
        reader.ReadValueSafe(out uint serverVersion);
        Plugin.IsServerModded = serverVersion == Plugin.ModVersionHash;
        if (Plugin.IsServerModded)
        {
            Plugin.Log("Server verified; custom skating inputs enabled.");
            return;
        }
        if (mismatch) return;
        mismatch = true;
        string warning = "[OPLSkating] Version mismatch: server v" + serverVersion +
            ", client v" + Plugin.ModVersionHash + ". Custom inputs disabled.";
        Plugin.LogError(warning);
        var chat = UnityEngine.Object.FindAnyObjectByType<ChatManager>();
        if (chat != null) chat.AddChatMessage(ChatMessage.CreateSystem(warning));
    }

    public void Shutdown()
    {
        if (manager != null)
        {
            try
            {
                if (registeredAsServer) manager.UnregisterNamedMessageHandler(PingMessage);
                if (registeredAsClient) manager.UnregisterNamedMessageHandler(PongMessage);
            }
            catch (ObjectDisposedException) { }
        }
        manager = null;
        session = null;
        registeredAsServer = false;
        registeredAsClient = false;
        mismatch = false;
        pingTimer = 0f;
        Plugin.IsServerModded = false;
    }

    private void OnDestroy() => Shutdown();
}
