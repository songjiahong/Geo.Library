using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GeoLibrary.Model;

namespace GeoLibrary.IO.GeoJson
{
    public static class GeoJsonWriter
    {
        public static string Write(Geometry geometry)
        {
            var builder = new StringBuilder();
            BuildGeometry(builder, geometry);

            return builder.ToString();
        }

        public static string Write(Feature feature)
        {
            var builder = new StringBuilder();
            BuildFeature(builder, feature);

            return builder.ToString();
        }

        public static string Write(FeatureCollection collection)
        {
            if (collection == null)
                throw new ArgumentNullException(nameof(collection));

            var builder = new StringBuilder();
            AppendType(builder, GeoJsonTypes.FeatureCollection, GeoJsonTypes.Features);
            AppendList(builder, collection.Features, BuildFeature);

            return builder.Append('}').ToString();
        }

        public static string ToGeoJson(this Geometry geometry)
        {
            return Write(geometry);
        }

        private static void BuildFeature(StringBuilder builder, Feature feature)
        {
            if (feature == null)
                throw new ArgumentException("Invalid feature");

            AppendType(builder, GeoJsonTypes.Feature, GeoJsonTypes.Geometry);
            if (feature.Geometry == null)
                builder.Append("null");
            else
                BuildGeometry(builder, feature.Geometry);

            builder.Append(", \"properties\": ");
            AppendValue(builder, feature.Properties, 0);

            if (feature.Id != null)
            {
                builder.Append(", \"id\": ");
                AppendValue(builder, feature.Id, 0);
            }

            builder.Append('}');
        }

        private static void BuildGeometry(StringBuilder builder, Geometry geometry)
        {
            if (geometry?.IsValid != true)
                throw new ArgumentException("Invalid geometry");

            switch (geometry)
            {
                case Point point:
                    AppendType(builder, GeoJsonTypes.Point);
                    AppendPoint(builder, point);
                    break;
                case LineString lineString:
                    AppendType(builder, GeoJsonTypes.LineString);
                    AppendLineString(builder, lineString);
                    break;
                case Polygon polygon:
                    AppendType(builder, GeoJsonTypes.Polygon);
                    AppendPolygon(builder, polygon);
                    break;
                case MultiPoint multiPoint:
                    AppendType(builder, GeoJsonTypes.MultiPoint);
                    AppendList(builder, multiPoint.Geometries, (b, x) => AppendPoint(b, (Point)x));
                    break;
                case MultiLineString multiLineString:
                    AppendType(builder, GeoJsonTypes.MultiLineString);
                    AppendList(builder, multiLineString.Geometries, (b, x) => AppendLineString(b, (LineString)x));
                    break;
                case MultiPolygon multiPolygon:
                    AppendType(builder, GeoJsonTypes.MultiPolygon);
                    AppendList(builder, multiPolygon.Geometries, (b, x) => AppendPolygon(b, (Polygon)x));
                    break;
                case GeometryCollection collection:
                    AppendType(builder, GeoJsonTypes.GeometryCollection, GeoJsonTypes.Geometries);
                    AppendList(builder, collection.Geometries, BuildGeometry);
                    break;
                default:
                    throw new ArgumentException($"Not supported geometry type: {geometry.GetType()}");
            }

            builder.Append('}');
        }

        private static void AppendType(StringBuilder builder, string type, string contentName = GeoJsonTypes.Coordinates)
        {
            builder.Append("{\"type\": \"").Append(type).Append("\",\"").Append(contentName).Append("\": ");
        }

        private static void AppendPoint(StringBuilder builder, Point point)
        {
            builder.Append('[')
                .Append(NumberScanner.Format(point.Longitude))
                .Append(", ")
                .Append(NumberScanner.Format(point.Latitude))
                .Append(']');
        }

        private static void AppendLineString(StringBuilder builder, LineString lineString)
        {
            AppendList(builder, lineString.Coordinates, AppendPoint);
        }

        private static void AppendPolygon(StringBuilder builder, Polygon polygon)
        {
            AppendList(builder, polygon.LineStrings, AppendLineString);
        }

        private static void AppendList<T>(StringBuilder builder, IList<T> items, Action<StringBuilder, T> append)
        {
            builder.Append('[');
            for (var i = 0; i < items.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                append(builder, items[i]);
            }

            builder.Append(']');
        }

        private static void AppendValue(StringBuilder builder, object value, int depth)
        {
            // also stops on a dictionary which contains itself
            if (depth > NumberScanner.MaxDepth)
                throw new ArgumentException("Properties are nested too deeply");

            switch (value)
            {
                case null:
                    builder.Append("null");
                    break;
                case string text:
                    AppendString(builder, text);
                    break;
                case bool boolean:
                    builder.Append(boolean ? "true" : "false");
                    break;
                case double number:
                    AppendDouble(builder, number);
                    break;
                case float number:
                    AppendDouble(builder, number);
                    break;
                case Enum enumeration:
                    AppendString(builder, enumeration.ToString());
                    break;
                case decimal _:
                case byte _:
                case sbyte _:
                case short _:
                case ushort _:
                case int _:
                case uint _:
                case long _:
                case ulong _:
                    builder.Append(((IFormattable)value).ToString(null, CultureInfo.InvariantCulture));
                    break;
                case DateTime dateTime:
                    AppendString(builder, dateTime.ToString("O", CultureInfo.InvariantCulture));
                    break;
                case DateTimeOffset dateTime:
                    AppendString(builder, dateTime.ToString("O", CultureInfo.InvariantCulture));
                    break;
                case IDictionary<string, object> members:
                    AppendMembers(builder, members, depth);
                    break;
                // any other dictionary would be written as a list of pairs, which is never expected
                case IEnumerable items when !(value is IDictionary):
                    builder.Append('[');
                    var isFirst = true;
                    foreach (var item in items)
                    {
                        if (isFirst == false)
                            builder.Append(", ");

                        isFirst = false;
                        AppendValue(builder, item, depth + 1);
                    }
                    builder.Append(']');
                    break;
                case Guid guid:
                    AppendString(builder, guid.ToString());
                    break;
                default:
                    throw new ArgumentException($"Not supported property type: {value.GetType()}");
            }
        }

        private static void AppendMembers(StringBuilder builder, IDictionary<string, object> members, int depth)
        {
            builder.Append('{');
            var isFirst = true;
            foreach (var member in members)
            {
                if (isFirst == false)
                    builder.Append(", ");

                isFirst = false;
                AppendString(builder, member.Key);
                builder.Append(": ");
                AppendValue(builder, member.Value, depth + 1);
            }

            builder.Append('}');
        }

        private static void AppendDouble(StringBuilder builder, double number)
        {
            if (double.IsNaN(number) || double.IsInfinity(number))
                throw new ArgumentException("NaN and Infinity can't be written to json");

            builder.Append(NumberScanner.Format(number));
        }

        private static void AppendString(StringBuilder builder, string text)
        {
            builder.Append('"');
            foreach (var ch in text)
            {
                if (ch == '"' || ch == '\\')
                    builder.Append('\\').Append(ch);
                else if (ch < ' ')
                    builder.Append("\\u").Append(((int)ch).ToString("x4", CultureInfo.InvariantCulture));
                else
                    builder.Append(ch);
            }

            builder.Append('"');
        }
    }
}
