using System;
using System.Collections.Generic;
using System.Linq;
using GeoLibrary.Model;

namespace GeoLibrary.IO.GeoJson
{
    /// <summary>
    /// Read GeoJSON (RFC 7946). Altitudes, bbox and foreign members are accepted but ignored.
    /// </summary>
    public class GeoJsonReader
    {
        /// <summary>
        /// Read a geometry. The geometry of a Feature is returned if the json is a Feature.
        /// </summary>
        public static Geometry Read(string json)
        {
            var members = JsonParser.ParseGeoJson(json);
            switch (GetGeoJsonType(members))
            {
                case GeoJsonTypes.Feature:
                    return ToFeature(members).Geometry;
                case GeoJsonTypes.FeatureCollection:
                    throw new ArgumentException("The json is a FeatureCollection, use FeatureCollection.FromGeoJson to read it");
                default:
                    return ToGeometry(members);
            }
        }

        public static Feature ReadFeature(string json)
        {
            return ToFeature(JsonParser.ParseGeoJson(json));
        }

        public static FeatureCollection ReadFeatureCollection(string json)
        {
            var members = JsonParser.ParseGeoJson(json);
            VerifyType(members, GeoJsonTypes.FeatureCollection);

            return new FeatureCollection(GetObjects(members, GeoJsonTypes.Features).Select(ToFeature));
        }

        private static Feature ToFeature(Dictionary<string, object> members)
        {
            VerifyType(members, GeoJsonTypes.Feature);

            members.TryGetValue(GeoJsonTypes.Geometry, out var geometry);
            if (geometry != null && !(geometry is Dictionary<string, object>))
                throw new ArgumentException("Invalid geometry of feature!");

            members.TryGetValue(GeoJsonTypes.Properties, out var properties);
            if (properties != null && !(properties is Dictionary<string, object>))
                throw new ArgumentException("Invalid properties of feature!");

            members.TryGetValue(GeoJsonTypes.Id, out var id);

            return new Feature(
                geometry == null ? null : ToGeometry((Dictionary<string, object>)geometry),
                (Dictionary<string, object>)properties)
            {
                Id = id
            };
        }

        private static Geometry ToGeometry(Dictionary<string, object> members)
        {
            var type = GetGeoJsonType(members);
            if (type == GeoJsonTypes.GeometryCollection)
                return new GeometryCollection(GetObjects(members, GeoJsonTypes.Geometries).Select(ToGeometry));

            if (members.TryGetValue(GeoJsonTypes.Coordinates, out var coordinates) == false)
                throw new ArgumentException("Missing required property!");

            switch (type)
            {
                case GeoJsonTypes.Point:
                    // an empty array is an empty point
                    return coordinates as Point ?? (ToList(coordinates, x => x).Count == 0 ? new Point() : throw InvalidCoordinates());
                case GeoJsonTypes.LineString:
                    return ToLineString(coordinates);
                case GeoJsonTypes.Polygon:
                    return ToPolygon(coordinates);
                case GeoJsonTypes.MultiPoint:
                    return new MultiPoint(ToList(coordinates, ToPoint));
                case GeoJsonTypes.MultiLineString:
                    return new MultiLineString(ToList(coordinates, ToLineString));
                case GeoJsonTypes.MultiPolygon:
                    return new MultiPolygon(ToList(coordinates, ToPolygon));
                default:
                    throw new ArgumentException($"Not supported type: {type}!");
            }
        }

        private static Point ToPoint(object coordinates)
        {
            return coordinates as Point ?? throw InvalidCoordinates();
        }

        private static LineString ToLineString(object coordinates)
        {
            return new LineString(ToList(coordinates, ToPoint));
        }

        private static Polygon ToPolygon(object coordinates)
        {
            return new Polygon(ToList(coordinates, ToLineString));
        }

        private static List<T> ToList<T>(object coordinates, Func<object, T> convert)
        {
            if (!(coordinates is List<object> items))
                throw InvalidCoordinates();

            var result = new List<T>(items.Count);
            foreach (var item in items)
            {
                result.Add(convert(item));
            }

            return result;
        }

        private static IEnumerable<Dictionary<string, object>> GetObjects(Dictionary<string, object> members, string name)
        {
            if (members.TryGetValue(name, out var value) == false)
                throw new ArgumentException("Missing required property!");

            if (!(value is List<object> items))
                throw new ArgumentException($"Invalid {name}!");

            return items.Select(x => x as Dictionary<string, object> ?? throw new ArgumentException($"Invalid {name}!"));
        }

        private static string GetGeoJsonType(Dictionary<string, object> members)
        {
            if (members.TryGetValue(GeoJsonTypes.Type, out var type) == false)
                throw new ArgumentException("Missing required property!");

            return type as string ?? throw new ArgumentException($"Not supported type: {type}!");
        }

        private static void VerifyType(Dictionary<string, object> members, string expected)
        {
            var type = GetGeoJsonType(members);
            if (type != expected)
                throw new ArgumentException($"Expect type {expected} but {type}!");
        }

        private static ArgumentException InvalidCoordinates()
        {
            return new ArgumentException("Invalid coordinates!");
        }
    }
}
