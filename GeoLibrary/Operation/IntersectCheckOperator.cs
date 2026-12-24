using System;
using System.Collections.Generic;
using System.Linq;
using GeoLibrary.Model;

namespace GeoLibrary.Operation
{
    internal class IntersectCheckOperator
    {
        public static bool IsIntersects(Point point1, Point point2)
        {
            if (point2?.IsValid != true)
            {
                return false;
            }
            return point2.Equals(point1);
        }

        public static bool IsIntersects(Point point, MultiPoint multiPoint)
        {
            if (point?.IsValid != true || multiPoint?.IsValid != true)
            {
                return false;
            }
            return multiPoint.Geometries.Any(x => x.Equals(point));
        }

        public static bool IsIntersects(MultiPoint multiPoint1, MultiPoint multiPoint2)
        {
            if (multiPoint1?.IsValid != true || multiPoint2?.IsValid != true)
            {
                return false;
            }

            foreach (Point point in multiPoint1.Geometries)
            {
                if (multiPoint2.Geometries.Any(x => x.Equals(point)))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Use the Winding number algorithm, refer to: http://geomalgorithms.com/a03-_inclusion.html
        /// </summary>
        /// <param name="point">The point to check</param>
        /// <param name="polygon">The polygon to check</param>
        /// <returns>true if intersect, false otherwise</returns>
        public static bool IsIntersects(Point point, Polygon polygon)
        {
            if (point?.IsValid != true || polygon?.IsValid != true)
            {
                return false;
            }

            var isIntersect = IsInside(point, polygon[0]);
            if (isIntersect == -1)
            {
                return false;
            }
            if (isIntersect == 0)
            {
                return true;
            }

            if (polygon.Count > 1)
            {
                // check the holes, if the point is inside one hole, it's outside the polygon
                for (int i = 1; i < polygon.Count; i++)
                {
                    isIntersect = IsInside(point, polygon[i]);
                    if (isIntersect == 0)
                    {
                        return true;
                    }
                    if (isIntersect == 1)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Check whether a point is inside a line string.
        /// Assume the last point in the line string is same as the first point
        /// </summary>
        /// <param name="point">The point to check</param>
        /// <param name="lineString">The line ring to check</param>
        /// <returns>1 if inside, 0 if on edge, -1 if outside</returns>
        private static int IsInside(Point point, LineString lineString)
        {
            int wn = 0;    // the  winding number counter
            for (int i = 0; i < lineString.Count - 1; i++)
            {
                if (IsOnSegment(point, lineString[i], lineString[i + 1]))
                {
                    return 0;
                }

                if (lineString[i].Latitude.LessOrEqual(point.Latitude))
                {
                    if (lineString[i + 1].Latitude.GreaterThan(point.Latitude))
                    {
                        // an upward crossing
                        if (IsLeft(lineString[i], lineString[i + 1], point) > 0)
                        {
                            // P left of  edge
                            ++wn;
                        }
                    }
                }
                else
                {
                    if (lineString[i + 1].Latitude.LessOrEqual(point.Latitude))
                    {
                        // a downward crossing
                        if (IsLeft(lineString[i], lineString[i + 1], point) < 0)
                        {
                            // P right of  edge
                            --wn;
                        }
                    }
                }
            }

            return wn == 0 ? -1 : 1;
        }

        /// <summary>
        /// tests if a point is Left|On|Right of an infinite line
        /// </summary>
        /// <param name="p0"></param>
        /// <param name="p1"></param>
        /// <param name="p2"></param>
        /// <returns>1 for p2 left of the line through p0 and p1, 0 for p2 on the line, -1 for p2 right of the line</returns>
        private static int IsLeft(Point p0, Point p1, Point p2)
        {
            return Math.Sign((p1.Longitude - p0.Longitude) * (p2.Latitude - p0.Latitude)
                             - (p2.Longitude - p0.Longitude) * (p1.Latitude - p0.Latitude));
        }

        /// <summary>
        /// Check whether the distance from a point p to the segment between point p0 and p1 is within the tolerance
        /// </summary>
        /// <param name="p"></param>
        /// <param name="p0"></param>
        /// <param name="p1"></param>
        /// <returns>true if on the segment</returns>
        private static bool IsOnSegment(Point p, Point p0, Point p1)
        {
            if (p.Longitude < Math.Min(p0.Longitude, p1.Longitude) - Constants.Eps
                || p.Longitude > Math.Max(p0.Longitude, p1.Longitude) + Constants.Eps
                || p.Latitude < Math.Min(p0.Latitude, p1.Latitude) - Constants.Eps
                || p.Latitude > Math.Max(p0.Latitude, p1.Latitude) + Constants.Eps)
            {
                return false;
            }

            var dx = p1.Longitude - p0.Longitude;
            var dy = p1.Latitude - p0.Latitude;
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length < Constants.Eps)
            {
                return true;
            }

            // the cross product is the distance to the line multiplied by the length of the segment
            var cross = dx * (p.Latitude - p0.Latitude) - dy * (p.Longitude - p0.Longitude);
            return Math.Abs(cross) < Constants.Eps * length;
        }

        /// <summary>
        /// Check geometries of any type, by comparing the points, line strings and polygons they consist of
        /// </summary>
        public static bool IsIntersects(Geometry geometry1, Geometry geometry2)
        {
            var parts1 = GetParts(geometry1);
            var parts2 = GetParts(geometry2);
            foreach (var part1 in parts1)
            {
                foreach (var part2 in parts2)
                {
                    if (part1.Envelope.IsIntersects(part2.Envelope) && IsPartIntersects(part1, part2))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static List<Part> GetParts(Geometry geometry)
        {
            var parts = new List<Part>();
            AddParts(geometry ?? throw new ArgumentNullException(nameof(geometry)), parts);
            return parts;
        }

        private static void AddParts(Geometry geometry, List<Part> parts)
        {
            switch (geometry)
            {
                case Point _:
                case LineString _:
                case Polygon _:
                    var envelope = geometry.GetEnvelope();
                    // invalid parts don't intersect with anything
                    if (envelope != null)
                    {
                        parts.Add(new Part(geometry, envelope));
                    }
                    break;
                case GeometryCollection collection:
                    foreach (var item in collection.Geometries)
                    {
                        AddParts(item, parts);
                    }
                    break;
                default:
                    throw new Exception("Not supported type!");
            }
        }

        private static bool IsPartIntersects(Part part1, Part part2)
        {
            if (part1.Geometry is Point point1)
            {
                return IsPointIntersects(point1, part2.Geometry);
            }

            if (part2.Geometry is Point point2)
            {
                return IsPointIntersects(point2, part1.Geometry);
            }

            if (IsAnySegmentIntersects(GetSegments(part1, part2.Envelope), GetSegments(part2, part1.Envelope)))
            {
                return true;
            }

            // Without crossing borders each one is completely inside or outside of the other, so one point is enough
            return part2.Geometry is Polygon polygon2 && IsIntersects(GetFirstPoint(part1.Geometry), polygon2)
                   || part1.Geometry is Polygon polygon1 && IsIntersects(GetFirstPoint(part2.Geometry), polygon1);
        }

        private static bool IsPointIntersects(Point point, Geometry geometry)
        {
            switch (geometry)
            {
                case Point other:
                    return IsIntersects(point, other);
                case Polygon polygon:
                    return IsIntersects(point, polygon);
                default:
                    var lineString = (LineString)geometry;
                    if (lineString.Count == 1)
                    {
                        return IsIntersects(point, lineString[0]);
                    }

                    for (var i = 1; i < lineString.Count; i++)
                    {
                        if (IsOnSegment(point, lineString[i - 1], lineString[i]))
                        {
                            return true;
                        }
                    }

                    return false;
            }
        }

        private static Point GetFirstPoint(Geometry geometry)
        {
            return geometry is Polygon polygon ? polygon[0][0] : ((LineString)geometry)[0];
        }

        /// <summary>
        /// Get the segments which can reach the envelope, ordered by their minimum longitude
        /// </summary>
        private static List<Segment> GetSegments(Part part, Envelope envelope)
        {
            var segments = new List<Segment>();
            if (part.Geometry is Polygon polygon)
            {
                foreach (var ring in polygon.LineStrings)
                {
                    AddSegments(ring, envelope, segments);
                }
            }
            else
            {
                AddSegments((LineString)part.Geometry, envelope, segments);
            }

            segments.Sort((x, y) => x.MinLongitude.CompareTo(y.MinLongitude));
            return segments;
        }

        private static void AddSegments(LineString lineString, Envelope envelope, List<Segment> segments)
        {
            // a single point is a segment without length
            for (var i = Math.Min(1, lineString.Count - 1); i < lineString.Count; i++)
            {
                var segment = new Segment(lineString[Math.Max(0, i - 1)], lineString[i]);
                if (segment.MinLongitude.LessOrEqual(envelope.MaxLongitude)
                    && segment.MaxLongitude.GreaterOrEqual(envelope.MinLongitude)
                    && segment.MinLatitude.LessOrEqual(envelope.MaxLatitude)
                    && segment.MaxLatitude.GreaterOrEqual(envelope.MinLatitude))
                {
                    segments.Add(segment);
                }
            }
        }

        /// <summary>
        /// Sweep over the longitude, and only compare the segments which overlap there
        /// </summary>
        private static bool IsAnySegmentIntersects(List<Segment> segments1, List<Segment> segments2)
        {
            int index1 = 0, index2 = 0;
            while (index1 < segments1.Count && index2 < segments2.Count)
            {
                var isFirst = segments1[index1].MinLongitude <= segments2[index2].MinLongitude;
                var current = isFirst ? segments1[index1++] : segments2[index2++];
                var others = isFirst ? segments2 : segments1;
                for (var i = isFirst ? index2 : index1; i < others.Count; i++)
                {
                    if (others[i].MinLongitude.GreaterThan(current.MaxLongitude))
                    {
                        break;
                    }

                    if (IsSegmentIntersects(current, others[i]))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsSegmentIntersects(Segment a, Segment b)
        {
            if (a.MinLatitude.GreaterThan(b.MaxLatitude) || b.MinLatitude.GreaterThan(a.MaxLatitude))
            {
                return false;
            }

            if (IsLeft(a.Start, a.End, b.Start) * IsLeft(a.Start, a.End, b.End) < 0
                && IsLeft(b.Start, b.End, a.Start) * IsLeft(b.Start, b.End, a.End) < 0)
            {
                return true;
            }

            // touching or overlapping
            return IsOnSegment(a.Start, b.Start, b.End) || IsOnSegment(a.End, b.Start, b.End)
                   || IsOnSegment(b.Start, a.Start, a.End) || IsOnSegment(b.End, a.Start, a.End);
        }

        private readonly struct Part
        {
            public Geometry Geometry { get; }
            public Envelope Envelope { get; }

            public Part(Geometry geometry, Envelope envelope)
            {
                Geometry = geometry;
                Envelope = envelope;
            }
        }

        private readonly struct Segment
        {
            public Point Start { get; }
            public Point End { get; }
            public double MinLongitude { get; }
            public double MaxLongitude { get; }
            public double MinLatitude { get; }
            public double MaxLatitude { get; }

            public Segment(Point start, Point end)
            {
                Start = start;
                End = end;
                MinLongitude = Math.Min(start.Longitude, end.Longitude);
                MaxLongitude = Math.Max(start.Longitude, end.Longitude);
                MinLatitude = Math.Min(start.Latitude, end.Latitude);
                MaxLatitude = Math.Max(start.Latitude, end.Latitude);
            }
        }
    }
}
