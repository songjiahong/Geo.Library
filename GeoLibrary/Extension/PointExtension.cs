using System;

namespace GeoLibrary.Model
{
    public static class PointExtension
    {
        public static bool IsBetweenLinear(this Point point, Point p1, Point p2)
        {
            if (point == p1 || point == p2)
                return true;

            if (p1 == p2)
                return false;

            var slopeDelta = (point.Latitude - p1.Latitude) * (p2.Longitude - point.Longitude) - (p2.Latitude - point.Latitude) * (point.Longitude - p1.Longitude);
            // it is the distance to the line multiplied by the length between p1 and p2
            if (Math.Abs(slopeDelta) >= Constants.Eps * p1.DistanceTo(p2))
                return false;

            if (!p1.Longitude.AlmostEqual(p2.Longitude))
                return point.Longitude.GreaterThan(p1.Longitude) == point.Longitude.LessThan(p2.Longitude);

            return point.Latitude.GreaterThan(p1.Latitude) == point.Latitude.LessThan(p2.Latitude);
        }

        public static double DistanceTo(this Point point, Point otherPoint)
        {
            return Math.Sqrt(Math.Pow(otherPoint.Longitude - point.Longitude, 2) + Math.Pow(otherPoint.Latitude - point.Latitude, 2));
        }

        /// <summary>
        /// Haversine distance from one point to another one.
        /// </summary>
        /// <param name="point">Current point</param>
        /// <param name="otherPoint">Target point</param>
        /// <returns>Return the distance in Kilometers</returns>
        public static double HaversineDistanceTo(this Point point, Point otherPoint)
        {
            var dLat = (otherPoint.Latitude - point.Latitude).ToRadian();
            var dLon = (otherPoint.Longitude - point.Longitude).ToRadian();
            var lat1 = point.Latitude.ToRadian();
            var lat2 = otherPoint.Latitude.ToRadian();

            var a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0) +
                    Math.Sin(dLon / 2.0) * Math.Sin(dLon / 2.0) * Math.Cos(lat1) * Math.Cos(lat2);
            var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(Math.Max(0, 1 - a)));
            return Constants.EarthMeanRadius * c;
        }

        /// <summary>
        /// Initial bearing of the great circle from one point to another one.
        /// </summary>
        /// <param name="point">Current point</param>
        /// <param name="otherPoint">Target point</param>
        /// <returns>Return the bearing in degrees clockwise from north, in [0, 360)</returns>
        public static double BearingTo(this Point point, Point otherPoint)
        {
            var dLon = (otherPoint.Longitude - point.Longitude).ToRadian();
            var lat1 = point.Latitude.ToRadian();
            var lat2 = otherPoint.Latitude.ToRadian();

            var y = Math.Sin(dLon) * Math.Cos(lat2);
            var x = Math.Cos(lat1) * Math.Sin(lat2) - Math.Sin(lat1) * Math.Cos(lat2) * Math.Cos(dLon);
            var bearing = Math.Atan2(y, x).ToDegree();
            if (bearing < 0)
                bearing += 360;

            // a tiny negative bearing is rounded to 360
            return bearing >= 360 ? 0 : bearing;
        }

        /// <summary>
        /// The point reached by travelling along a great circle.
        /// </summary>
        /// <param name="point">Start point</param>
        /// <param name="bearing">Initial bearing in degrees clockwise from north</param>
        /// <param name="distance">Distance in Kilometers</param>
        /// <returns>Return the destination point</returns>
        public static Point DestinationPoint(this Point point, double bearing, double distance)
        {
            var angle = distance / Constants.EarthMeanRadius;
            var direction = bearing.ToRadian();
            var lat1 = point.Latitude.ToRadian();

            var sinLat2 = Math.Sin(lat1) * Math.Cos(angle) + Math.Cos(lat1) * Math.Sin(angle) * Math.Cos(direction);
            sinLat2 = Math.Max(-1, Math.Min(1, sinLat2));
            var dLon = Math.Atan2(
                Math.Sin(direction) * Math.Sin(angle) * Math.Cos(lat1),
                Math.Cos(angle) - Math.Sin(lat1) * sinLat2);

            var longitude = point.Longitude + dLon.ToDegree();
            if (longitude > 180)
                longitude -= 360;
            else if (longitude < -180)
                longitude += 360;

            return new Point(longitude, Math.Asin(sinLat2).ToDegree());
        }
    }
}
