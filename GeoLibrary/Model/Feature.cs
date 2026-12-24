using System.Collections.Generic;
using GeoLibrary.IO.GeoJson;

namespace GeoLibrary.Model
{
    /// <summary>
    /// GeoJSON feature: a geometry with properties
    /// </summary>
    public class Feature
    {
        /// <summary>
        /// Optional identifier, a string or a number
        /// </summary>
        public object Id { get; set; }

        /// <summary>
        /// The geometry, null if the feature is unlocated
        /// </summary>
        public Geometry Geometry { get; set; }

        /// <summary>
        /// The properties, never null. Values read from json are string, bool, long, double, null,
        /// List&lt;object&gt; or Dictionary&lt;string, object&gt;.
        /// </summary>
        public IDictionary<string, object> Properties { get; }

        public Feature(Geometry geometry, IDictionary<string, object> properties = null)
        {
            Geometry = geometry;
            Properties = properties ?? new Dictionary<string, object>();
        }

        public Feature() : this(null)
        {
        }

        public static Feature FromGeoJson(string json)
        {
            return GeoJsonReader.ReadFeature(json);
        }

        public string ToGeoJson()
        {
            return GeoJsonWriter.Write(this);
        }
    }
}
