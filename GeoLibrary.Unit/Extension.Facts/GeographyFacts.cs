using System;
using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.Extension.Facts
{
    public class GeographyFacts
    {
        private const double EarthRadius = 6371;

        [Theory]
        [InlineData("POINT (1 2)", 1, 2, 1, 2)]
        [InlineData("LINESTRING (30 10, 10 30, 40 40)", 10, 10, 40, 40)]
        [InlineData("GEOMETRYCOLLECTION (POINT (-5 3), MULTIPOLYGON (((0 0, 7 0, 7 -8, 0 0))))", -5, -8, 7, 3)]
        public void Should_get_envelope(string wkt, double minLng, double minLat, double maxLng, double maxLat)
        {
            var envelope = Geometry.FromWkt(wkt).GetEnvelope();

            new[] { envelope.MinLongitude, envelope.MinLatitude, envelope.MaxLongitude, envelope.MaxLatitude }
                .ShouldBe(new[] { minLng, minLat, maxLng, maxLat });
        }

        [Fact]
        public void Envelope_of_invalid_geometry_should_be_null()
        {
            new Point().GetEnvelope().ShouldBeNull();
            new MultiPolygon().GetEnvelope().ShouldBeNull();
        }

        [Fact]
        public void Envelope_should_check_relations()
        {
            var envelope = new Envelope(0, 0, 10, 20);

            envelope.Center.ShouldBe(new Point(5, 10));
            envelope.Contains(new Point(10, 20)).ShouldBeTrue();
            envelope.Contains(new Point(10.1, 20)).ShouldBeFalse();
            envelope.Contains(new Point()).ShouldBeFalse();
            envelope.IsIntersects(new Envelope(10, 20, 30, 30)).ShouldBeTrue();
            envelope.IsIntersects(new Envelope(11, 0, 30, 30)).ShouldBeFalse();
            envelope.ToPolygon().Area.ShouldBe(200);
            Should.Throw<ArgumentException>(() => new Envelope(1, 0, 0, 1));
            Should.Throw<ArgumentException>(() => new Envelope(double.NaN, 0, 0, 1));
        }

        [Theory]
        [InlineData(0, 0, 0, 10, 0)]
        [InlineData(0, 0, 10, 0, 90)]
        [InlineData(0, 0, 0, -10, 180)]
        [InlineData(0, 0, -10, 0, 270)]
        [InlineData(179, 0, -179, 0, 90)]
        public void Should_calculate_bearing(double lng1, double lat1, double lng2, double lat2, double expected)
        {
            new Point(lng1, lat1).BearingTo(new Point(lng2, lat2)).ShouldBe(expected, 1e-9);
        }

        [Theory]
        [InlineData(151.2093, -33.8688, 230, 713)]
        [InlineData(179.9, 10, 90, 500)]
        [InlineData(-179.9, 60, 300, 2000)]
        [InlineData(10, 85, 20, 1500)]
        public void Destination_should_agree_with_distance_and_bearing(double lng, double lat, double bearing, double distance)
        {
            var start = new Point(lng, lat);

            var destination = start.DestinationPoint(bearing, distance);

            destination.IsValid.ShouldBeTrue();
            start.HaversineDistanceTo(destination).ShouldBe(distance, 1e-6);
            start.BearingTo(destination).ShouldBe(bearing, 1e-6);
        }

        [Fact]
        public void Opposite_points_should_be_half_circumference_away()
        {
            for (var lat = -90d; lat <= 90; lat += 0.7)
            {
                for (var lng = -180d; lng <= 0; lng += 7.3)
                {
                    new Point(lng, lat).HaversineDistanceTo(new Point(lng + 180, -lat)).ShouldBe(Math.PI * EarthRadius, 0.01);
                }
            }
        }

        [Fact]
        public void Should_calculate_length()
        {
            var line = new LineString(new[] { new Point(0, 0), new Point(90, 0), new Point(90, 90) });

            line.HaversineLength().ShouldBe(Math.PI * EarthRadius, 1e-6);
            new LineString().HaversineLength().ShouldBe(0);
        }

        [Fact]
        public void Should_calculate_spherical_area()
        {
            // the band between latitude 0 and 30 is half of the hemisphere
            var expected = 2 * Math.PI * EarthRadius * EarthRadius * 0.5 / 36;
            var box = (Polygon)Geometry.FromWkt("POLYGON ((0 0, 10 0, 10 30, 0 30, 0 0))");
            var crossing = (Polygon)Geometry.FromWkt("POLYGON ((175 0, 175 30, -175 30, -175 0, 175 0))");
            var withHole = new Polygon(new[] { box[0], new Envelope(1, 1, 2, 2).ToPolygon()[0] });

            box.SphericalArea().ShouldBe(expected, 1e-3);
            crossing.SphericalArea().ShouldBe(expected, 1e-3);
            withHole.SphericalArea().ShouldBe(expected - new Envelope(1, 1, 2, 2).ToPolygon().SphericalArea(), 1e-3);
            new Polygon().SphericalArea().ShouldBe(0);
        }

        [Theory]
        [InlineData("(-1 -1, 3 -1, 3 3, -1 3, -1 -1)", "(0 0, 0 1, 1 1, 1 0, 0 0)", 15)]
        [InlineData("(-1 -1, 3 -1, 3 3, -1 3, -1 -1)", "(0 0, 1 0, 1 1, 0 1, 0 0)", 15)]
        [InlineData("(-1 -1, -1 3, 3 3, 3 -1, -1 -1)", "(0 0, 1 0, 1 1, 0 1, 0 0)", -15)]
        [InlineData("(-1 -1, -1 3, 3 3, 3 -1, -1 -1)", "(0 0, 0 1, 1 1, 1 0, 0 0)", -15)]
        public void Holes_should_be_subtracted_in_any_direction(string outer, string hole, double area)
        {
            var polygon = (Polygon)Geometry.FromWkt($"POLYGON ({outer}, {hole})");

            polygon.Area.ShouldBe(area, 1e-9);
            polygon.CalculateCentroid().ShouldBe(new Point(15.5 / 15, 15.5 / 15));
        }
    }
}
