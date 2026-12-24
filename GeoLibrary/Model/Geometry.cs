using System;
using GeoLibrary.IO.GeoJson;
using GeoLibrary.IO.Wkb;
using GeoLibrary.IO.Wkt;
using GeoLibrary.Operation;

namespace GeoLibrary.Model
{
    public abstract class Geometry
    {
        public abstract bool IsValid { get; }
        public abstract Geometry Clone();

        public static Geometry FromWkt(string wkt)
        {
            return WktReader.Read(wkt);
        }

        public static Geometry FromWkbHex(string wkbHex)
        {
            return WkbReader.Read(wkbHex);
        }

        public static Geometry FromWkb(byte[] wkb)
        {
            return WkbReader.Read(wkb);
        }

        public static Geometry FromGeoJson(string json)
        {
            return GeoJsonReader.Read(json);
        }

        public virtual Geometry Union(Geometry other)
        {
            throw new Exception("Not supported type!");
        }

        /// <summary>
        /// Check whether the geometries share at least one point. Touching counts, and polygons include their inside.
        /// </summary>
        /// <param name="other">Geometry of any type</param>
        /// <returns>true if intersect, false otherwise or if any of them is invalid</returns>
        public virtual bool IsIntersects(Geometry other)
        {
            return IntersectCheckOperator.IsIntersects(this, other);
        }

        public virtual Geometry Intersection(Geometry other)
        {
            throw new Exception("Not supported type!");
        }

        public virtual Geometry Difference(Geometry other)
        {
            throw new Exception("Not supported type!");
        }

        public virtual Geometry SymDifference(Geometry other)
        {
            throw new Exception("Not supported type!");
        }
    }
}
