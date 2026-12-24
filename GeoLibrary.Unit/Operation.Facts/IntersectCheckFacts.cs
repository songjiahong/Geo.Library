using System;
using System.Linq;
using GeoLibrary.IO.Wkt;
using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.Operation.Facts
{
    public class IntersectCheckFacts
    {
        private const string Box = "POLYGON ((0 0, 10 0, 10 10, 0 10, 0 0))";
        private const string BoxWithHole = "POLYGON ((0 0, 10 0, 10 10, 0 10, 0 0), (2 2, 8 2, 8 8, 2 8, 2 2))";

        [Theory]
        // polygon and polygon
        [InlineData(Box, "POLYGON ((5 5, 15 5, 15 15, 5 15, 5 5))", true)]
        [InlineData(Box, "POLYGON ((4 4, 6 4, 6 6, 4 4))", true)]
        [InlineData(Box, Box, true)]
        [InlineData(Box, "POLYGON ((4 -5, 6 -5, 6 15, 4 15, 4 -5))", true)] // no vertex is inside of the other
        [InlineData(Box, "POLYGON ((10 2, 20 2, 20 8, 10 8, 10 2))", true)] // share an edge
        [InlineData(Box, "POLYGON ((10 10, 20 10, 20 20, 10 10))", true)] // share a vertex
        [InlineData(Box, "POLYGON ((11 0, 20 0, 20 10, 11 0))", false)]
        [InlineData(Box, "POLYGON ((9 12, 12 9, 12 12, 9 12))", false)] // only the envelopes overlap
        [InlineData(BoxWithHole, "POLYGON ((4 4, 6 4, 6 6, 4 4))", false)] // in the hole
        [InlineData(BoxWithHole, "POLYGON ((4 4, 8 4, 6 6, 4 4))", true)] // touch the hole
        [InlineData(BoxWithHole, "POLYGON ((2 2, 8 2, 8 8, 2 8, 2 2))", true)] // fill the hole
        [InlineData(BoxWithHole, "POLYGON ((-1 -1, 11 -1, 11 11, -1 11, -1 -1))", true)]
        // line string
        [InlineData(Box, "LINESTRING (-5 5, 15 5)", true)]
        [InlineData(Box, "LINESTRING (4 4, 6 6)", true)]
        [InlineData(Box, "LINESTRING (-5 5, 5 16)", false)]
        [InlineData(BoxWithHole, "LINESTRING (4 4, 6 6)", false)]
        [InlineData(BoxWithHole, "LINESTRING (4 4, 9 4)", true)]
        [InlineData("LINESTRING (0 0, 10 10)", "LINESTRING (0 10, 10 0)", true)]
        [InlineData("LINESTRING (0 0, 10 10)", "LINESTRING (5 5, 5 9)", true)]
        [InlineData("LINESTRING (0 0, 10 0)", "LINESTRING (5 0, 15 0)", true)] // overlap
        [InlineData("LINESTRING (0 0, 10 0)", "LINESTRING (11 0, 15 0)", false)]
        [InlineData("LINESTRING (0 0, 10 0)", "LINESTRING (0 1, 10 1)", false)]
        [InlineData("LINESTRING (5 5)", Box, true)]
        [InlineData("LINESTRING (5 5)", "LINESTRING (0 0, 10 10)", true)]
        // point
        [InlineData("POINT (5 5)", "LINESTRING (0 0, 10 10)", true)]
        [InlineData("POINT (0 0)", "LINESTRING (0 0, 10 10)", true)]
        [InlineData("POINT (5 5.1)", "LINESTRING (0 0, 10 10)", false)]
        [InlineData("POINT (5 5)", "LINESTRING (5 5)", true)]
        [InlineData("POINT (5 5)", "MULTIPOLYGON (((20 20, 21 20, 21 21, 20 20)), ((0 0, 10 0, 10 10, 0 10, 0 0)))", true)]
        // collections
        [InlineData("MULTIPOINT (20 20, 5 5)", Box, true)]
        [InlineData("MULTIPOINT (20 20, 5 5)", BoxWithHole, false)]
        [InlineData("MULTIPOINT (20 20, 5 5)", "MULTILINESTRING ((0 1, 1 1), (0 5, 9 5))", true)]
        [InlineData("MULTIPOLYGON (((20 20, 21 20, 21 21, 20 20)), ((4 4, 6 4, 6 6, 4 4)))", Box, true)]
        [InlineData("MULTIPOLYGON (((20 20, 21 20, 21 21, 20 20)), ((4 4, 6 4, 6 6, 4 4)))", BoxWithHole, false)]
        [InlineData("GEOMETRYCOLLECTION (POINT (20 20), LINESTRING (4 4, 9 4))", BoxWithHole, true)]
        [InlineData("GEOMETRYCOLLECTION (POINT (20 20), LINESTRING (4 4, 6 4))", BoxWithHole, false)]
        // invalid
        [InlineData(Box, "POLYGON EMPTY", false)]
        [InlineData(Box, "POLYGON ((4 4, 6 4, 6 6))", false)]
        [InlineData("LINESTRING EMPTY", "GEOMETRYCOLLECTION EMPTY", false)]
        public void Should_check_all_types(string wkt1, string wkt2, bool expected)
        {
            var geometry1 = Geometry.FromWkt(wkt1);
            var geometry2 = Geometry.FromWkt(wkt2);

            geometry1.IsIntersects(geometry2).ShouldBe(expected);
            geometry2.IsIntersects(geometry1).ShouldBe(expected);
        }

        [Theory]
        [InlineData(1e-4)] // edges of 11 m
        [InlineData(1e-3)]
        [InlineData(1)]
        public void Border_tolerance_should_not_depend_on_the_size(double size)
        {
            const double lng = 151, lat = -33;
            var box = new Envelope(lng, lat, lng + size, lat + size).ToPolygon();

            box.IsPointInside(new Point(lng + size / 2, lat + size / 2)).ShouldBeTrue();
            box.IsPointInside(new Point(lng + size / 2, lat)).ShouldBeTrue();
            foreach (var gap in new[] { 5e-8, 1e-6, 5e-5 })
            {
                box.IsPointInside(new Point(lng + size / 2, lat - gap)).ShouldBeFalse();
                box.IsPointInside(new Point(lng - gap, lat + size / 2)).ShouldBeFalse();
                box.IsIntersects(new Envelope(lng - size, lat, lng - gap, lat + size).ToPolygon()).ShouldBeFalse();
            }
        }

        [Fact]
        public void Simplify_should_keep_small_corners()
        {
            var line = new LineString(new[] { new Point(151, -33), new Point(151.00005, -32.99995), new Point(151.0001, -33) });

            line.Simplify(true);

            line.Count.ShouldBe(3);
        }

        [Theory]
        [InlineData(100)]
        [InlineData(0.001)]
        public void Triangles_should_agree_with_separating_axis_theorem(double size)
        {
            var random = new Random(7);
            var counts = new int[2];
            for (var i = 0; i < 20000; i++)
            {
                var a = RandomTriangle(random, size);
                var b = RandomTriangle(random, size);
                var gap = Math.Max(GetGap(a, b), GetGap(b, a));
                if (Math.Abs(gap) < 1e-7)
                    continue; // depends on the tolerance

                var expected = gap < 0;
                counts[expected ? 1 : 0]++;
                new Polygon(a).IsIntersects(new Polygon(b)).ShouldBe(expected, $"{i}: {new Polygon(a).ToWkt()} {new Polygon(b).ToWkt()}");
            }

            counts.Min().ShouldBeGreaterThan(1000);
        }

        private static Point[] RandomTriangle(Random random, double size)
        {
            double x = random.NextDouble() * size / 2, y = random.NextDouble() * size / 2;
            var points = Enumerable.Range(0, 3)
                .Select(_ => new Point(x + random.NextDouble() * size / 3, y + random.NextDouble() * size / 3 - size / 4)).ToList();
            points.Add(points[0]);
            return points.ToArray();
        }

        /// <summary>
        /// Largest gap between the triangles along the normals of the edges of a, negative if they overlap on all of them
        /// </summary>
        private static double GetGap(Point[] a, Point[] b)
        {
            var result = double.MinValue;
            for (var i = 0; i < 3; i++)
            {
                double nx = a[i + 1].Latitude - a[i].Latitude, ny = a[i].Longitude - a[i + 1].Longitude;
                var length = Math.Sqrt(nx * nx + ny * ny);
                var pa = a.Select(p => (p.Longitude * nx + p.Latitude * ny) / length).ToList();
                var pb = b.Select(p => (p.Longitude * nx + p.Latitude * ny) / length).ToList();
                result = Math.Max(result, Math.Max(pb.Min() - pa.Max(), pa.Min() - pb.Max()));
            }

            return result;
        }
    }
}
