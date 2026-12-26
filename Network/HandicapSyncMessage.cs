using Mirror;

namespace Handicaps.Network
{
    public struct HandicapSyncMessage : NetworkMessage
    {
        public ulong PlayerId;
        public int StartingScore;
        public float PowerScale;
    }
}