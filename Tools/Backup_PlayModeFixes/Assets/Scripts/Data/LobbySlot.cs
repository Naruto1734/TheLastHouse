using Unity.Collections;
using Unity.Netcode;

namespace TheLastHouse.Data
{
    /// <summary>
    /// Blittable, network-serializable lobby slot replicated to all five clients.
    /// </summary>
    public struct LobbySlot : INetworkSerializable
    {
        public ulong ClientId;
        public FixedString32Bytes DisplayName;
        public bool IsHost;
        public bool IsReady;
        public byte AvatarId;
        public bool IsConnected;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref DisplayName);
            serializer.SerializeValue(ref IsHost);
            serializer.SerializeValue(ref IsReady);
            serializer.SerializeValue(ref AvatarId);
            serializer.SerializeValue(ref IsConnected);
        }

        public string Name
        {
            get { return DisplayName.ToString(); }
            set { DisplayName = new FixedString32Bytes(value); }
        }
    }
}
