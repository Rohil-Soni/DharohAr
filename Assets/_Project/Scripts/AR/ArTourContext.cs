using DharohAR.Content;

namespace DharohAR.AR
{
    /// <summary>What the AR scene's screens need, set up by <see cref="ArTourBootstrap"/>.</summary>
    public class ArTourContext
    {
        public string SiteId;
        public SiteManifest Manifest;
        public PlacementController Placement;
        public ChunkStreamer Streamer;
    }
}
