using Handicaps.Data;
using Mirror;

namespace Handicaps.Network
{
     public static class HandicapNetwork
    {

        private static bool _serializersRegistered;

        public static void EnsureSerializers()
        {
            if (_serializersRegistered)
                return;

            Writer<HandicapSyncMessage>.write = (writer, msg) =>
            {
                writer.WriteULong(msg.PlayerId);
                writer.WriteInt(msg.StartingScore);
                writer.WriteFloat(msg.PowerScale);
            };

            Reader<HandicapSyncMessage>.read = reader => new HandicapSyncMessage
            {
                PlayerId = reader.ReadULong(),
                StartingScore = reader.ReadInt(),
                PowerScale = reader.ReadFloat()
            };

            _serializersRegistered = true;
        }

        public static void RegisterHandlers()
        {
            EnsureSerializers();
            NetworkClient.RegisterHandler<HandicapSyncMessage>(OnSyncReceived, false);
        }

        // Call on the host whenever a player's handicap changes or a new match starts
        public static void HostSetAndBroadcast(ulong playerId, int startingScore, float powerScale)
        {
            if (!NetworkServer.active || playerId == 0UL)
                return;

            EnsureSerializers();

            var clamped = new PlayerHandicap(startingScore, powerScale);
            HandicapState.Set(playerId, clamped.StartingScore, clamped.PowerScale);

            NetworkServer.SendToAll(new HandicapSyncMessage
            {
                PlayerId = playerId,
                StartingScore = clamped.StartingScore,
                PowerScale = clamped.PowerScale
            });
        }

        public static void HostBroadcastAll()
        {
            if (!NetworkServer.active)
                return;

            EnsureSerializers();
            
            foreach (var kvp in HandicapState.All)
            {
                NetworkServer.SendToAll(new HandicapSyncMessage
                {
                    PlayerId = kvp.Key,
                    StartingScore = kvp.Value.StartingScore,
                    PowerScale = kvp.Value.PowerScale
                });
            }
        }
        private static void OnSyncReceived(HandicapSyncMessage msg)
        {
            HandicapState.Set(msg.PlayerId, msg.StartingScore, msg.PowerScale);
        }
    }
}