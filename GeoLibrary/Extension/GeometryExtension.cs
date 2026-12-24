using System;
using System.Collections.Generic;
using System.Linq;

namespace GeoLibrary.Model
{
    public static class GeometryExtension
    {
        /// <summary>
        /// Bounding box of the geometry
        /// </summary>
        /// <returns>The bounding box, or null if the geometry is invalid</returns>
        public static Envelope GetEnvelope(this Geometry geometry)
        {
            if (geometry?.IsValid != true)
                return null;

            double minLongitude = double.MaxValue, minLatitude = double.MaxValue;
            double maxLongitude = double.MinValue, maxLatitude = double.MinValue;
            foreach (var point in GetPoints(geometry))
            {
                minLongitude = Math.Min(minLongitude, point.Longitude);
                minLatitude = Math.Min(minLatitude, point.Latitude);
                maxLongitude = Math.Max(maxLongitude, point.Longitude);
                maxLatitude = Math.Max(maxLatitude, point.Latitude);
            }

            return new Envelope(minLongitude, minLatitude, maxLongitude, maxLatitude);
        }

        /// <summary>
        /// Length of the line string on the earth surface, based on the Haversine distance
        /// </summary>
        /// <returns>Return the length in Kilometers</returns>
        public static double HaversineLength(this LineString lineString)
        {
            var length = 0d;
            for (var i = 1; i < lineString.Count; i++)
            {
                length += lineString[i - 1].HaversineDistanceTo(lineString[i]);
            }

            return length;
        }

        /// <summary>
        /// Area of the polygon on the earth surface, holes excluded. The earth is treated as a sphere.
        /// Algorithm comes from "Some Algorithms for Polygons on a Sphere", Chamberlain and Duquette, JPL 2007.
        /// Polygons containing a pole are not supported.
        /// </summary>
        /// <returns>Return the area in square Kilometers, 0 if the polygon is invalid</returns>
        public static double SphericalArea(this Polygon polygon)
        {
            if (polygon?.IsValid != true)
                return 0;

            return polygon.LineStrings.Select((ring, i) => i == 0 ? SphericalArea(ring) : -SphericalArea(ring)).Sum();
        }

        private static double SphericalArea(LineString ring)
        {
            var sum = 0d;
            for (var i = 1; i < ring.Count; i++)
            {
                var delta = ring[i].Longitude - ring[i - 1].Longitude;
                // go the short way around if the edge crosses the antimeridian
                if (delta > 180)
                    delta -= 360;
                else if (delta < -180)
                    delta += 360;

                sum += delta.ToRadian() * (Math.Sin(ring[i - 1].Latitude.ToRadian()) + Math.Sin(ring[i].Latitude.ToRadian()));
            }

            return Math.Abs(sum) * Constants.EarthMeanRadius * Constants.EarthMeanRadius / 2;
        }

        private static IEnumerable<Point> GetPoints(Geometry geometry)
        {
            switch (geometry)
            {
                case Point point:
                    return new[] { point };
                case LineString lineString:
                    return lineString.Coordinates;
                case Polygon polygon:
                    return polygon.LineStrings.SelectMany(x => x.Coordinates);
                case GeometryCollection collection:
                    return collection.Geometries.SelectMany(GetPoints);
                default:
                    throw new ArgumentException($"Not supported geometry type: {geometry.GetType()}");
            }
        }
    }
}
