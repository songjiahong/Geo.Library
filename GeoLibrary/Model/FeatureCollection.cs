using System.Collections.Generic;
using System.Linq;
using GeoLibrary.IO.GeoJson;

namespace GeoLibrary.Model
{
    /// <summary>
    /// GeoJSON feature collection
    /// </summary>
    public class FeatureCollection
    {
        public IList<Feature> Features { get; }

        public FeatureCollection(IEnumerable<Feature> features)
        {
            Features = (features ?? new Feature[0]).ToList();
        }

        public FeatureCollection() : this(null)
        {
        }

        public static FeatureCollection FromGeoJson(string json)
        {
            return GeoJsonReader.ReadFeatureCollection(json);
        }

        public string ToGeoJson()
        {
            return GeoJsonWriter.Write(this);
        }
    }
}
