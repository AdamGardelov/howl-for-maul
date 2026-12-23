using System;
namespace FrostMaze.Simulation.Online
{
    /// <summary>Ordered, reliable messages between two machines.</summary>
    public interface IPacketConnection : IDisposable
    {
        bool Closed { get; }
        string Error { get; }
        void Send(Packet packet);
        bool TryRead(out Packet packet);
        void CloseAfterFlush();
    }
}
