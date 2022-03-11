using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.Model.Facts
{
    public class PolygonFacts
    {
        [Fact]
        public void If_polygon_is_empty_then_it_should_be_invalid()
        {
            var polygon = new Polygon();

            polygon.Count.ShouldBe(0);
            polygon.IsEmpty.ShouldBeTrue();
            polygon.IsValid.ShouldBeFalse();
            polygon.HasHole.ShouldBeFalse();
        }

        [Fact]
        public void If_polygon_with_invalid_linestring_then_it_should_be_invalid()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-180.1, 90) }) });

            polygon.Count.ShouldBe(1);
            polygon.IsValid.ShouldBeFalse();
            polygon.HasHole.ShouldBeFalse();
        }

        [Fact]
        public void If_polygon_with_not_close_linestring_then_it_should_be_invalid()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(120, 30) }) });

            polygon.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void If_polygon_with_close_linestring_then_it_should_be_valid()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(0, 0), new Point(120, 30), new Point(-120, 30) }) });

            polygon.IsValid.ShouldBeTrue();
        }

        [Fact]
        public void A_polygon_should_not_equal_to_a_none_polygon()
        {
            var polygon = new Polygon();
            var other = new Point();

            polygon.Equals(other).ShouldBeFalse();
        }

        [Fact]
        public void A_valid_polygon_should_not_equal_an_invalid_polygon()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(0, 0), new Point(120, 30), new Point(-120, 30) }) });
            var other = new Polygon();

            polygon.Equals(other).ShouldBeFalse();
            (polygon != other).ShouldBeTrue();
        }

        [Fact]
        public void If_polygon_with_same_linestring_then_it_should_equal()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(0, 0), new Point(120, 30), new Point(-120, 30) }) });
            var other = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(0, 0), new Point(120, 30), new Point(-120, 30) }) });

            polygon.Equals(other).ShouldBeTrue();
            (polygon != other).ShouldBeFalse();
        }

        [Fact]
        public void Clone_an_invalid_polygon_should_be_invalid()
        {
            var polygon = new Polygon();

            polygon.Clone().IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Clone_a_valid_polygon_should_be_valid_and_equal()
        {
            var polygon = new Polygon(new[] { new LineString(new[] { new Point(-120, 30), new Point(0, 0), new Point(120, 30), new Point(-120, 30) }) });

            var copied = polygon.Clone();

            copied.IsValid.ShouldBeTrue();
            copied.Equals(polygon).ShouldBeTrue();
        }

        [Fact]
        public void Rectangle_polygon_should_have_centroid_on_center()
        {
            var polygon = new Polygon(new[] { new Point(-10, -10), new Point(10, -10), new Point(10, 10), new Point(-10, 10), new Point(-10, -10) });
            var expectedCentroid = new Point(0, 0);

            var centroid = polygon.CalculateCentroid();
            centroid.Equals(expectedCentroid).ShouldBeTrue();
        }

        [Fact]
        public void Triangle_polygon_should_have_centroid_on_center()
        {
            var polygon = new Polygon(new[] { new Point(-9, -9), new Point(9, -9), new Point(9, 9), new Point(-9, -9) });
            var expectedCentroid = new Point(3, -3);

            var centroid = polygon.CalculateCentroid();
            centroid.Equals(expectedCentroid).ShouldBeTrue();
        }

        [Fact]
        public void Simple_polygon_should_have_centroid_on_center()
        {
            var polygon = new Polygon(new[]
            {
                new Point(0, 0),
                new Point(5, 0),
                new Point(5, 5),
                new Point(3, 5),
                new Point(3, 3),
                new Point(1, 3),
                new Point(1, 5),
                new Point(0, 5),
                new Point(0, 0),
            });
            var expectedCentroid = new Point(2.595238095238095, 2.214285714285714);

            var centroid = polygon.CalculateCentroid();
            centroid.Equals(expectedCentroid).ShouldBeTrue();
        }

        [Fact]
        public void Polygon_with_one_hole_should_have_centroid_on_center()
        {
            var polygon = new Polygon(new[]
                {
                    new LineString(new [] {
                        new Point(-1, -1), new Point(3, -1), new Point(3, 3), new Point(-1, 3), new Point(-1, -1)
                    }),
                    new LineString(new [] {
                        new Point(0, 0), new Point(0, 2), new Point(2, 2), new Point(2, 0), new Point(0, 0)
                    })
                });

            var expectedCentroid = new Point(1, 1);

            var centroid = polygon.CalculateCentroid();
            centroid.Equals(expectedCentroid).ShouldBeTrue();
        }

        [Fact]
        public void Simple_polygon_should_have_correct_area()
        {
            var polygon = new Polygon(new[]
            {
                new Point(0, 0),
                new Point(5, 0),
                new Point(5, 5),
                new Point(3, 5),
                new Point(3, 3),
                new Point(1, 3),
                new Point(1, 5),
                new Point(0, 5),
                new Point(0, 0),
            });
            var expectedArea = 21d;

            var area = polygon.Area;
            area.Equals(expectedArea).ShouldBeTrue();
        }

        [Fact]
        public void Polygon_with_one_hole_should_have_correct_area()
        {
            var polygon = new Polygon(new[]
                {
                    new LineString(new [] {
                        new Point(-1, -1), new Point(3, -1), new Point(3, 3), new Point(-1, 3), new Point(-1, -1)
                    }),
                    new LineString(new [] {
                        new Point(0, 0), new Point(0, 2), new Point(2, 2), new Point(2, 0), new Point(0, 0)
                    })
                });

            var expectedArea = 12d;

            var area = polygon.Area;
            area.Equals(expectedArea).ShouldBeTrue();
        }
    }
}
