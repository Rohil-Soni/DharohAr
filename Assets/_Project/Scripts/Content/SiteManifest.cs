using System.Collections.Generic;
using Newtonsoft.Json;

namespace DharohAR.Content
{
    /// <summary>
    /// Site manifest (§4.2). The same shape is bundled offline and served by the API online.
    /// </summary>
    public class SiteManifest
    {
        public string Id;
        public int Version;
        public LocalizedText Name = new LocalizedText();
        public LocalizedText Description = new LocalizedText();
        public SiteLocation Location = new SiteLocation();
        public ModelInfo Model = new ModelInfo();
        public List<PoiInfo> Pois = new List<PoiInfo>();
        public List<TrailInfo> Trails = new List<TrailInfo>();

        public EraInfo FindEra(string eraId)
        {
            foreach (var era in Model.Eras)
                if (era.Id == eraId)
                    return era;
            return null;
        }

        public PoiInfo FindPoi(string poiId)
        {
            foreach (var poi in Pois)
                if (poi.Id == poiId)
                    return poi;
            return null;
        }
    }

    public class SiteLocation
    {
        public double Lat;
        public double Lng;
        [JsonProperty("radius_m")] public float RadiusM = 150f;
    }

    public class GeoPoint
    {
        public double Lat;
        public double Lng;
    }

    public class ModelInfo
    {
        public float Scale = 1f;
        public string DefaultEra;
        public List<EraInfo> Eras = new List<EraInfo>();
    }

    public class EraInfo
    {
        public string Id;
        public LocalizedText Label = new LocalizedText();
        public LocalizedText YearLabel;
        /// <summary>Citation backing this era (must-have 12).</summary>
        public LocalizedText Source;
        /// <summary>Optional RGB multiplier applied to chunk materials (placeholder eras).</summary>
        public float[] Tint;
        public List<ChunkInfo> Chunks = new List<ChunkInfo>();
    }

    public class ChunkInfo
    {
        public string Id;
        /// <summary>Path relative to the site folder (bundled) — or null when <see cref="Url"/> is set (online).</summary>
        public string Path;
        public string Url;
        public string Sha256;
        public long Bytes;
        public int Priority;
        /// <summary>Model-space metres. Negative means always loaded.</summary>
        public float LoadDistance = -1f;
        /// <summary>Optional model-space centre used for distance before the chunk is loaded.</summary>
        public float[] Center;

        [JsonIgnore] public bool AlwaysLoaded => LoadDistance < 0f;
    }

    public class PoiInfo
    {
        public string Id;
        public LocalizedText Title = new LocalizedText();
        public LocalizedText Text = new LocalizedText();
        public LocalizedText Audio;
        public float[] ModelPosition;
        public GeoPoint Geo;
        [JsonProperty("arriveRadius_m")] public float ArriveRadiusM = 15f;
        public List<QuizQuestion> Quiz;
    }

    public class QuizQuestion
    {
        public LocalizedText Q = new LocalizedText();
        public LocalizedList Options = new LocalizedList();
        public int AnswerIndex;
        public LocalizedText Explanation;
    }

    public class TrailInfo
    {
        public string Id;
        public LocalizedText Title = new LocalizedText();
        public List<string> PoiIds = new List<string>();
        public string Badge;
    }
}
