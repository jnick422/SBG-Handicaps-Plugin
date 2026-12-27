using System.Linq;
using Mirror;

namespace SwingHandicap.Network
{
    public struct SwingPowerMessage : NetworkMessage
    {
        public ulong PlayerId;
        public float Power;
    }

    /// <summary>Sends power settings from the host to everyone else.</summary>
    internal static class SwingNetwork
    {
        public static void RegisterHandlers()
        {
            Writer<SwingPowerMessage>.write = (writer, msg) =>
            {
                writer.WriteULong(msg.PlayerId);
                writer.WriteFloat(msg.Power);
            };

            Reader<SwingPowerMessage>.read = reader => new SwingPowerMessage
            {
                PlayerId = reader.ReadULong(),
                Power = reader.ReadFloat()
            };

            NetworkClient.RegisterHandler<SwingPowerMessage>(
                msg => SwingState.Set(msg.PlayerId, new SwingPower(msg.Power)), false);
        }

        public static void HostSet(ulong playerId, float power)
        {
            if (!NetworkServer.active || playerId == 0UL)
                return;

            SwingState.Set(playerId, new SwingPower(power));
            Send(playerId);
        }

        public static void HostSendAll()
        {
            if (!NetworkServer.active)
                return;

            foreach (ulong playerId in SwingState.All.Keys.ToList())
                Send(playerId);
        }

        private static void Send(ulong playerId)
            => NetworkServer.SendToAll(new SwingPowerMessage
            {
                PlayerId = playerId,
                Power = SwingState.Get(playerId).Value
            });
    }
}
