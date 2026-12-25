using System.Reflection;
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

        /// <summary>
        /// ILPP does not always emit an equality checker for NetworkVariable&lt;T&gt;[] fields.
        /// Register a bytewise/mailbox-safe equality delegate before writing LobbySlot values.
        /// </summary>
        public static void EnsureNetworkVariableEquality()
        {
            if (NetworkVariableSerialization<LobbySlot>.AreEqual == null)
            {
                PropertyInfo prop = typeof(NetworkVariableSerialization<LobbySlot>).GetProperty("AreEqual",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (prop != null)
                {
                    prop.SetValue(null, (NetworkVariableSerialization<LobbySlot>.EqualsDelegate)
                        delegate(ref LobbySlot a, ref LobbySlot b)
                        {
                            return a.ClientId == b.ClientId && a.DisplayName.Equals(b.DisplayName) &&
                                a.IsHost == b.IsHost && a.IsReady == b.IsReady &&
                                a.AvatarId == b.AvatarId && a.IsConnected == b.IsConnected;
                        });
                }
            }
            if (UserNetworkVariableSerialization<LobbySlot>.WriteValue == null)
            {
                UserNetworkVariableSerialization<LobbySlot>.WriteValue =
                    delegate(FastBufferWriter writer, in LobbySlot value)
                    {
                        LobbySlot copy = value;
                        writer.WriteNetworkSerializable(copy);
                    };
            }
            if (UserNetworkVariableSerialization<LobbySlot>.ReadValue == null)
            {
                UserNetworkVariableSerialization<LobbySlot>.ReadValue =
                    delegate(FastBufferReader reader, out LobbySlot value)
                    {
                        reader.ReadNetworkSerializable(out value);
                    };
            }
            if (UserNetworkVariableSerialization<LobbySlot>.DuplicateValue == null)
            {
                UserNetworkVariableSerialization<LobbySlot>.DuplicateValue =
                    delegate(in LobbySlot value, ref LobbySlot duplicatedValue)
                    {
                        duplicatedValue = value;
                    };
            }
        }
    }
}
