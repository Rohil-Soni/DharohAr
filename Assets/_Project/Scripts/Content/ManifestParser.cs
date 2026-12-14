using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace DharohAR.Content
{
    public class ManifestException : Exception
    {
        public ManifestException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>Parses and validates a site manifest.</summary>
    public static class ManifestParser
    {
        static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore
        };

        public static SiteManifest Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new ManifestException("Manifest is empty.");
            SiteManifest manifest;
            try
            {
                manifest = JsonConvert.DeserializeObject<SiteManifest>(json, Settings);
            }
            catch (JsonException e)
            {
                throw new ManifestException($"Manifest is not valid JSON: {e.Message}", e);
            }
            Validate(manifest);
            return manifest;
        }

        public static void Validate(SiteManifest m)
        {
            if (m == null) throw new ManifestException("Manifest is null.");
            if (string.IsNullOrEmpty(m.Id)) throw new ManifestException("Manifest has no id.");
            if (m.Model == null || m.Model.Eras == null || m.Model.Eras.Count == 0)
                throw new ManifestException($"{m.Id}: model has no eras.");
            if (m.Model.Scale <= 0f) throw new ManifestException($"{m.Id}: model scale must be positive.");
            if (string.IsNullOrEmpty(m.Model.DefaultEra)) m.Model.DefaultEra = m.Model.Eras[0].Id;
            if (m.FindEra(m.Model.DefaultEra) == null)
                throw new ManifestException($"{m.Id}: default era '{m.Model.DefaultEra}' not found.");

            var eraIds = new HashSet<string>();
            foreach (var era in m.Model.Eras)
            {
                if (string.IsNullOrEmpty(era.Id) || !eraIds.Add(era.Id))
                    throw new ManifestException($"{m.Id}: era ids must be unique and non-empty.");
                var chunkIds = new HashSet<string>();
                foreach (var c in era.Chunks)
                {
                    if (string.IsNullOrEmpty(c.Id) || !chunkIds.Add(c.Id))
                        throw new ManifestException($"{m.Id}/{era.Id}: chunk ids must be unique and non-empty.");
                    if (string.IsNullOrEmpty(c.Path) && string.IsNullOrEmpty(c.Url))
                        throw new ManifestException($"{m.Id}/{era.Id}/{c.Id}: chunk needs a path or url.");
                }
            }

            var poiIds = new HashSet<string>();
            foreach (var poi in m.Pois)
            {
                if (string.IsNullOrEmpty(poi.Id) || !poiIds.Add(poi.Id))
                    throw new ManifestException($"{m.Id}: POI ids must be unique and non-empty.");
                if (poi.ModelPosition != null && poi.ModelPosition.Length != 3)
                    throw new ManifestException($"{m.Id}/{poi.Id}: modelPosition needs 3 numbers.");
                if (poi.Quiz == null) continue;
                foreach (var q in poi.Quiz)
                {
                    var options = q.Options.Get(LocalizedText.Fallback);
                    if (q.AnswerIndex < 0 || q.AnswerIndex >= options.Count)
                        throw new ManifestException($"{m.Id}/{poi.Id}: quiz answerIndex out of range.");
                }
            }

            foreach (var trail in m.Trails)
            foreach (var id in trail.PoiIds)
                if (!poiIds.Contains(id))
                    throw new ManifestException($"{m.Id}: trail '{trail.Id}' references unknown POI '{id}'.");
        }
    }
}
