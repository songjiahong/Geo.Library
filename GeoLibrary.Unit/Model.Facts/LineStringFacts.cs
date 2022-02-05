using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.Model.Facts
{
    public class LineStringFacts
    {
        [Fact]
        public void If_linestring_is_empty_then_it_should_be_invalid()
        {
            var lineString = new LineString();

            lineString.IsEmpty.ShouldBeTrue();
            lineString.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void If_linestring_with_invalid_point_then_it_should_be_invalid()
        {
            var lineString = new LineString(new[] { new Point(-180.1, 90) });

            lineString.IsValid.ShouldBeFalse();
        }

        [Fact]
        public void If_linestring_with_valid_point_then_it_should_be_valid()
        {
            var lineString = new LineString(new[] { new Point(-120, 30) });

            lineString.IsValid.ShouldBeTrue();
        }

        [Fact]
        public void If_linestring_with_one_point_then_it_should_be_close()
        {
            var lineString = new LineString(new[] { new Point(-120, 30) });

            lineString.IsClosed.ShouldBeTrue();
        }

        [Fact]
        public void If_linestring_with_none_overlap_point_then_it_should_not_be_close()
        {
            var lineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70) });

            lineString.IsClosed.ShouldBeFalse();
        }

        [Fact]
        public void If_linestring_with_last_overlap_point_then_it_should_be_close()
        {
            var lineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(0, 0), new Point(-120, 30) });

            lineString.IsClosed.ShouldBeTrue();
        }

        [Fact]
        public void If_linestring_with_some_overlap_point_then_simplify_should_remove_some_point()
        {
            var lineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(20, 70), new Point(0, 0), new Point(-120, 30), new Point(-120, 30) });
            var expectedLineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(0, 0), new Point(-120, 30) });

            (lineString == expectedLineString).ShouldBeFalse();
            lineString.Simplify();
            (lineString == expectedLineString).ShouldBeTrue();
        }

        [Fact]
        public void If_linestring_with_some_overlap_point_and_collinear_edges_then_simplify_no_collinear_should_not_remove_collinear_point()
        {
            var lineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(20, 70), new Point(20, 30), new Point(20, 0), new Point(0, 0), new Point(-120, 30), new Point(-120, 30) });
            var expectedLineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(20, 30), new Point(20, 0), new Point(0, 0), new Point(-120, 30) });

            lineString.Simplify(false);
            (lineString == expectedLineString).ShouldBeTrue();
        }

        [Fact]
        public void If_linestring_with_some_overlap_point_and_collinear_edges_then_simplify_should_remove_some_point()
        {
            var lineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(20, 70), new Point(20, 30), new Point(20, 0), new Point(0, 0), new Point(-120, 30), new Point(-120, 30) });
            var expectedLineString = new LineString(new[] { new Point(-120, 30), new Point(20, 70), new Point(20, 0), new Point(0, 0), new Point(-120, 30) });

            lineString.Simplify(true);
            (lineString == expectedLineString).ShouldBeTrue();
        }

        [Fact]
        public void A_linestring_should_not_equal_to_a_none_linestring()
        {
            var lineString = new LineString();
            var other = new Point();

            lineString.Equals(other).ShouldBeFalse();
        }

        [Fact]
        public void A_valid_linestring_should_not_equal_an_invalid_linestring()
        {
            var lineString = new LineString(new[] { new Point(-120, 30) });
            var other = new LineString();

            lineString.Equals(other).ShouldBeFalse();
            (lineString != other).ShouldBeTrue();
        }

        [Fact]
        public void Two_valid_linestrings_with_different_points_should_not_equal()
        {
            var lineString = new LineString(new[] { new Point(-120, 30) });
            var other = new LineString(new[] { new Point(120, 50) });

            lineString.Equals(other).ShouldBeFalse();
            (lineString == other).ShouldBeFalse();
        }

        [Fact]
        public void Two_valid_linestrings_with_different_length_should_not_equal()
        {
            var lineString = new LineString(new[] { new Point(120, 50) });
            var other = new LineString(new[] { new Point(120, 50), new Point(100, 30) });

            lineString.Equals(other).ShouldBeFalse();
            (lineString == other).ShouldBeFalse();
        }

        [Fact]
        public void Two_valid_linestrings_with_same_points_should_equal()
        {
            var lineString = new LineString(new[] { new Point(120, 50) });
            var other = new LineString(new[] { new Point(120, 50) });

            lineString.Equals(other).ShouldBeTrue();
            (lineString == other).ShouldBeTrue();
        }

        [Fact]
        public void One_valid_linestring_should_equal_to_itself()
        {
            var lineString = new LineString(new[] { new Point(120, 50) });

            lineString.Equals(lineString).ShouldBeTrue();
        }

        [Fact]
        public void Two_null_linestrings_should_equal()
        {
            LineString lineString = null, other = null;

            (lineString == other).ShouldBeTrue();
        }

        [Fact]
        public void One_null_linestring_should_not_equal_a_none_null_linestring()
        {
            LineString lineString = new LineString(), other = null;

            (lineString == other).ShouldBeFalse();
        }

        [Fact]
        public void One_none_null_linestring_should_not_equal_a_null_linestring()
        {
            LineString lineString = null, other = new LineString();

            (lineString == other).ShouldBeFalse();
        }

        [Fact]
        public void Clone_an_invalid_linestring_should_still_invalid()
        {
            var lineString = new LineString();

            lineString.Clone().IsValid.ShouldBeFalse();
        }

        [Fact]
        public void Clone_a_valid_linestring_should_equal()
        {
            var lineString = new LineString(new[] { new Point(120, 50) });

            lineString.Clone().Equals(lineString).ShouldBeTrue();
        }
    }
}
