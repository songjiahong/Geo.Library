using GeoLibrary.Model;
using System;

namespace GeoLibrary.Operation
{
    public class Rotation
    {
        private readonly Point southPole;
        private readonly Mode mode;

        public enum Mode
        {
            ToRotated,
            ToRegular
        }

        /// <summary>
        /// Convert points between the regular and a rotated pole grid
        /// </summary>
        /// <param name="southPole">The virtual southpole, the "rotation axis" </param>
        /// <param name="mode">The direction of the conversion</param>
        public Rotation(Point southPole, Mode mode)
        {
            this.southPole = southPole;
            this.mode = mode;
        }

        public Point Convert(Point point)
        {
            return Convert(point.Latitude, point.Longitude);
        }

        public Point Convert(double latitude, double longitude)
        {
            // Convert degrees to radians
            longitude = longitude.ToRadian();
            latitude = latitude.ToRadian();

            // Rotation around y-axis
            double theta = 90 + southPole.Latitude;

            // Rotation around z-axis
            double phi = southPole.Longitude;

            // Convert degrees to radians
            phi = phi.ToRadian();
            theta = theta.ToRadian();

            // Convert from spherical to cartesian coordinates
            double x = Math.Cos(longitude) * Math.Cos(latitude);
            double y = Math.Sin(longitude) * Math.Cos(latitude);
            double z = Math.Sin(latitude);

            double zNew;
            double yNew;
            double xNew;

            if (mode == Mode.ToRotated)
            {
                // Regular -> Rotated
                xNew = Math.Cos(theta) * Math.Cos(phi) * x + Math.Cos(theta) * Math.Sin(phi) * y + Math.Sin(theta) * z;
                yNew = -Math.Sin(phi) * x + Math.Cos(phi) * y;
                zNew = -Math.Sin(theta) * Math.Cos(phi) * x - Math.Sin(theta) * Math.Sin(phi) * y + Math.Cos(theta) * z;
            }
            else
            {
                // Rotated -> Regular
                phi = -phi;
                theta = -theta;
                xNew = Math.Cos(theta) * Math.Cos(phi) * x + Math.Sin(phi) * y + Math.Sin(theta) * Math.Cos(phi) * z;
                yNew = -Math.Cos(theta) * Math.Sin(phi) * x + Math.Cos(phi) * y - Math.Sin(theta) * Math.Sin(phi) * z;
                zNew = -Math.Sin(theta) * x + Math.Cos(theta) * z;
            }

            // Convert cartesian back to spherical coordinates
            double newLongitude = Math.Atan2(yNew, xNew);
            double newLatitude = Math.Asin(zNew);

            // Convert radians back to degrees
            newLongitude = newLongitude.ToDegree();
            newLatitude = newLatitude.ToDegree();

            return new Point(newLongitude, newLatitude);
        }

        public static Point GetAntipode(Point p)
        {
            double latitude = p.Latitude * -1;
            double longitude = p.Longitude > 0 ? p.Longitude - 180 : p.Longitude + 180;
            return new Point(longitude, latitude);
        }
    }
}
