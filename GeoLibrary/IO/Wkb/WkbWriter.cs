using GeoLibrary.Model;
using System;
using System.IO;

namespace GeoLibrary.IO.Wkb
{
    public static class WkbWriter
    {
        public static byte[] Write(Geometry geometry)
        {
            if (geometry?.IsValid != true)
            {
                throw new ArgumentException("Invalid geometry");
            }

            using (MemoryStream memoryStream = new MemoryStream())
            {
                using (var writer = new BinaryWriter(memoryStream))
                {
                    WriteGeometry(geometry, writer);

                    return memoryStream.ToArray();
                }
            }
        }

        public static string WriteHex(Geometry geometry)
        {
            return ToHex(Write(geometry));
        }

        public static byte[] ToWkb(this Geometry geometry)
        {
            return Write(geometry);
        }

        public static string ToWkbHex(this Geometry geometry)
        {
            return WriteHex(geometry);
        }

        private static string ToHex(byte[] bytes)
        {
            const string digits = "0123456789ABCDEF";
            var chars = new char[bytes.Length * 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                chars[i * 2] = digits[bytes[i] >> 4];
                chars[i * 2 + 1] = digits[bytes[i] & 0xF];
            }

            return new string(chars);
        }

        private static GeometryType GetGeometryType(Geometry geometry)
        {
            if (geometry is Point)
                return GeometryType.Point;
            if (geometry is MultiPoint)
                return GeometryType.MultiPoint;
            if (geometry is LineString)
                return GeometryType.LineString;
            if (geometry is Polygon)
                return GeometryType.Polygon;
            if (geometry is MultiPolygon)
                return GeometryType.MultiPolygon;
            if (geometry is MultiLineString)
                return GeometryType.MultiLineString;
            if (geometry is GeometryCollection)
                return GeometryType.GeometryCollection;

            throw new ArgumentException($"Not supported geometry {geometry.GetType().Name}");
        }

        private static void WriteGeometry(Geometry geometry, BinaryWriter writer)
        {
            writer.Write(true);

            // assume xy dimension only and no srid now
            var geoType = GetGeometryType(geometry);
            writer.Write((UInt32)Dimension.Xy + (UInt32)geoType);

            switch (geometry)
            {
                case Point point:
                    WritePoint(point, writer);
                    break;
                case LineString lineString:
                    WriteLineString(lineString, writer);
                    break;
                case Polygon polygon:
                    WritePolygon(polygon, writer);
                    break;
                case GeometryCollection collection:
                    WriteGeometryCollection(collection, writer);
                    break;
                default:
                    break;
            }
        }

        private static void WritePoint(Point point, BinaryWriter writer)
        {
            writer.Write(point.Longitude);
            writer.Write(point.Latitude);
        }

        private static void WriteLineString(LineString lineString, BinaryWriter writer)
        {
            writer.Write((UInt32)lineString.Count);
            for (int i = 0; i < lineString.Count; i++)
            {
                WritePoint(lineString[i], writer);
            }
        }

        private static void WritePolygon(Polygon polygon, BinaryWriter writer)
        {
            writer.Write((UInt32)polygon.Count);
            for (int i = 0; i < polygon.Count; i++)
            {
                WriteLineString(polygon[i], writer);
            }
        }

        private static void WriteGeometryCollection(GeometryCollection collection, BinaryWriter writer)
        {
            writer.Write((UInt32)collection.Count);
            for (int i = 0; i < collection.Count; i++)
            {
                WriteGeometry(collection[i], writer);
            }
        }
    }
}
