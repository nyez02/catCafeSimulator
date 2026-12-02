using Unity.Netcode;
using UnityEngine;

namespace CatCafe.Multiplayer
{
    /// <summary>
    /// Gói dữ liệu gọn nhẹ đồng bộ vị trí, hướng xoay và trạng thái của từng chú mèo từ Host -> Client (10 Hz).
    /// </summary>
    public struct CatNetSnapshot : INetworkSerializable
    {
        public Vector3 Position;
        public float RotY;
        public byte State;
        public byte Happiness;
        public byte Hunger;
        public byte Stamina;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref RotY);
            serializer.SerializeValue(ref State);
            serializer.SerializeValue(ref Happiness);
            serializer.SerializeValue(ref Hunger);
            serializer.SerializeValue(ref Stamina);
        }
    }

    /// <summary>
    /// Gói dữ liệu gọn nhẹ đồng bộ vị trí, hướng xoay và trạng thái di chuyển của từng khách hàng từ Host -> Client (10 Hz).
    /// </summary>
    public struct CustomerNetSnapshot : INetworkSerializable
    {
        public Vector3 Position;
        public float RotY;
        public byte IsMoving;
        public byte IsVIP;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref RotY);
            serializer.SerializeValue(ref IsMoving);
            serializer.SerializeValue(ref IsVIP);
        }
    }
}
