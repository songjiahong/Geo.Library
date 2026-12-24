using System;

namespace GeoLibrary.Model
{
    /// <summary>
    /// Axis aligned bounding box. Boxes crossing the antimeridian are not supported.
    /// </summary>
    public sealed class Envelope
    {
        public double MinLongitude { get; }
        public double MinLatitude { get; }
        public double MaxLongitude { get; }
        public double MaxLatitude { get; }

        public Point Center => new Point((MinLongitude + MaxLongitude) / 2, (MinLatitude + MaxLatitude) / 2);

        public Envelope(double minLongitude, double minLatitude, double maxLongitude, double maxLatitude)
        {
            // negated so that NaN is rejected as well
            if (!(minLongitude <= maxLongitude) || !(minLatitude <= maxLatitude))
                throw new ArgumentException("The minimum should not be greater than the maximum");

            MinLongitude = minLongitude;
            MinLatitude = minLatitude;
            MaxLongitude = maxLongitude;
            MaxLatitude = maxLatitude;
        }

        /// <summary>
        /// Whether the point is inside or on the border
        /// </summary>
        public bool Contains(Point point)
        {
            return point?.IsValid == true
                   && point.Longitude.GreaterOrEqual(MinLongitude)
                   && point.Longitude.LessOrEqual(MaxLongitude)
                   && point.Latitude.GreaterOrEqual(MinLatitude)
                   && point.Latitude.LessOrEqual(MaxLatitude);
        }

        /// <summary>
        /// Whether the envelopes overlap or touch
        /// </summary>
        public bool IsIntersects(Envelope other)
        {
            return other != null
                   && MinLongitude.LessOrEqual(other.MaxLongitude)
                   && MaxLongitude.GreaterOrEqual(other.MinLongitude)
                   && MinLatitude.LessOrEqual(other.MaxLatitude)
                   && MaxLatitude.GreaterOrEqual(other.MinLatitude);
        }

        public Polygon ToPolygon()
        {
            return new Polygon(new[]
            {
                new Point(MinLongitude, MinLatitude),
                new Point(MaxLongitude, MinLatitude),
                new Point(MaxLongitude, MaxLatitude),
                new Point(MinLongitude, MaxLatitude),
                new Point(MinLongitude, MinLatitude)
            });
        }
    }
}
