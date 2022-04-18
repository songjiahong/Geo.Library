using GeoLibrary.Operation;
using System;
using System.Collections.Generic;
using System.Linq;

namespace GeoLibrary.Model
{
    public class MultiPolygon : GeometryCollection
    {
        public MultiPolygon(IEnumerable<Polygon> polygons) : base(polygons)
        {
        }

        public MultiPolygon() : this(null)
        {
        }

        public override bool IsValid => base.IsValid && Geometries.All(x => x is Polygon);

        public override bool Equals(object obj)
        {
            if (!(obj is MultiPolygon other)) return false;

            if (ReferenceEquals(this, other)) return true;

            if (IsValid != other.IsValid)
                return false;

            if (!IsValid)
                return true;

            if (Count != other.Count)
                return false;

            for (var i = 0; i < Count; i++)
            {
                if (this[i].Equals(other[i]) == false)
                    return false;
            }

            return true;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public bool IsPointInside(Point point)
        {
            return IsIntersects(point);
        }

        public override bool IsIntersects(Geometry other)
        {
            switch (other)
            {
                case Point point:
                    foreach (Polygon polygon in Geometries)
                    {
                        if (IntersectCheckOperator.IsIntersects(point, polygon))
                        {
                            return true;
                        }
                    }
                    return false;
                case MultiPoint multiPoint:
                    foreach (Point pt in multiPoint.Geometries)
                    {
                        foreach (Polygon polygon in Geometries)
                        {
                            if (IntersectCheckOperator.IsIntersects(pt, polygon))
                            {
                                return true;
                            }
                        }
                    }
                    return false;
                case Polygon polygon:
                default:
                    throw new Exception("Not supported type!");
            }
        }

        public static bool operator ==(MultiPolygon left, MultiPolygon right)
        {
            return left?.Equals(right) ?? ReferenceEquals(right, null);
        }

        public static bool operator !=(MultiPolygon left, MultiPolygon right)
        {
            return !(left == right);
        }

        protected override GeometryCollection CreateNew()
        {
            return new MultiPolygon();
        }
    }
}
