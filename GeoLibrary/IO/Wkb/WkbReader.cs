using GeoLibrary.Model;
using System;
using System.Collections.Generic;
using System.IO;

namespace GeoLibrary.IO.Wkb
{
    /// <summary>
    /// Read WKB, in both ISO and EWKB flavours. SRID, Z and M values are accepted but ignored since the library is 2D.
    /// </summary>
    public class WkbReader
    {
        public static Geometry Read(string wkbHex)
        {
            if (string.IsNullOrEmpty(wkbHex) || wkbHex.Length % 2 != 0)
            {
                throw new ArgumentException("Invalid hex wkb string");
            }

            return Read(FromHex(wkbHex));
        }

        public static Geometry Read(byte[] wkb)
        {
            if (wkb == null || wkb.Length == 0)
            {
                throw new ArgumentException("Invalid wkb");
            }

            using (var stream = new MemoryStream(wkb, false))
            {
                using (var reader = new EndianBinaryReader(stream))
                {
                    return Parse(reader, 0);
                }
            }
        }

        private static byte[] FromHex(string hex)
        {
            var bytes = new byte[hex.Length / 2];
            for (var i = 0; i < bytes.Length; i++)
            {
                bytes[i] = (byte)(FromHex(hex[i * 2]) << 4 | FromHex(hex[i * 2 + 1]));
            }

            return bytes;
        }

        private static int FromHex(char ch)
        {
            if (ch >= '0' && ch <= '9')
                return ch - '0';

            var lower = ch | 0x20;
            if (lower >= 'a' && lower <= 'f')
                return lower - 'a' + 10;

            throw new FormatException($"Invalid hex character '{ch}'");
        }

        private static Geometry Parse(EndianBinaryReader reader, int depth)
        {
            if (depth > NumberScanner.MaxDepth)
                throw new ArgumentException("Invalid wkb! Nested too deeply");

            reader.IsBigEndian = !reader.ReadBoolean();
            var header = reader.ReadUInt32();

            // EWKB marks the dimensions with flags, ISO adds 1000 (Z), 2000 (M) or 3000 (ZM) to the type
            var type = header & ~(Constants.ZFlag | Constants.MFlag | Constants.SridFlag);
            var geomType = (GeometryType)(type % 1000);
            var dimension = (Dimension)(type - type % 1000);
            if (dimension > Dimension.Xyzm)
                throw new NotSupportedException($"Not supported geometry type: {type}");

            var hasZ = (header & Constants.ZFlag) != 0 || dimension == Dimension.Xyz || dimension == Dimension.Xyzm;
            var hasM = (header & Constants.MFlag) != 0 || dimension == Dimension.Xym || dimension == Dimension.Xyzm;
            var ignoredOrdinates = (hasZ ? 1 : 0) + (hasM ? 1 : 0);

            if ((header & Constants.SridFlag) != 0)
            {
                reader.ReadUInt32();
            }

            switch (geomType)
            {
                case GeometryType.Point:
                    return ReadPoint(reader, ignoredOrdinates);
                case GeometryType.LineString:
                    return ReadLineString(reader, ignoredOrdinates);
                case GeometryType.Polygon:
                    return ReadPolygon(reader, ignoredOrdinates);
                case GeometryType.MultiPoint:
                    return new MultiPoint(ReadGeometries<Point>(reader, depth));
                case GeometryType.MultiLineString:
                    return new MultiLineString(ReadGeometries<LineString>(reader, depth));
                case GeometryType.MultiPolygon:
                    return new MultiPolygon(ReadGeometries<Polygon>(reader, depth));
                case GeometryType.GeometryCollection:
                    return new GeometryCollection(ReadGeometries<Geometry>(reader, depth));
                default:
                    throw new NotSupportedException($"Not supported geometry type: {geomType}");
            }
        }

        private static List<T> ReadGeometries<T>(EndianBinaryReader reader, int depth) where T : Geometry
        {
            var count = reader.ReadUInt32();
            var geometries = new List<T>();
            for (var i = 0; i < count; i++)
            {
                if (!(Parse(reader, depth + 1) is T geometry))
                    throw new ArgumentException($"Expect {typeof(T).Name} but empty or another type for index {i}");

                geometries.Add(geometry);
            }

            return geometries;
        }

        private static Point ReadPoint(EndianBinaryReader reader, int ignoredOrdinates)
        {
            var point = new Point(reader.ReadDouble(), reader.ReadDouble());
            for (var i = 0; i < ignoredOrdinates; i++)
            {
                reader.ReadDouble();
            }

            return point;
        }

        private static LineString ReadLineString(EndianBinaryReader reader, int ignoredOrdinates)
        {
            var pointCount = reader.ReadUInt32();
            var points = new List<Point>();
            for (var i = 0; i < pointCount; i++)
            {
                points.Add(ReadPoint(reader, ignoredOrdinates));
            }

            return new LineString(points);
        }

        private static Polygon ReadPolygon(EndianBinaryReader reader, int ignoredOrdinates)
        {
            var ringCount = reader.ReadUInt32();
            if (ringCount == 0)
                return null;

            var rings = new List<LineString>();
            for (var i = 0; i < ringCount; i++)
            {
                rings.Add(ReadLineString(reader, ignoredOrdinates));
            }

            return new Polygon(rings);
        }
    }
}
