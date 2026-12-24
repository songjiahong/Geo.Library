using System;
using System.Collections.Generic;
using System.Linq;
using GeoLibrary.IO.GeoJson;
using GeoLibrary.IO.Wkb;
using GeoLibrary.IO.Wkt;
using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.IO.Facts
{
    public class AllGeometryTypesFacts
    {
        [Theory]
        [InlineData("POINT (0.1 -20.5)")]
        [InlineData("LINESTRING (30 10, 10 30, 40 40)")]
        [InlineData("POLYGON ((35 10, 45 45, 15 40, 10 20, 35 10), (20 30, 35 35, 30 20, 20 30))")]
        [InlineData("MULTIPOINT (10 40, 40 30)")]
        [InlineData("MULTILINESTRING ((10 10, 20 20), (40 40, 30 30, 40 20))")]
        [InlineData("MULTIPOLYGON (((40 40, 20 45, 45 30, 40 40)), ((20 35, 10 30, 10 10, 20 35), (30 20, 20 15, 20 25, 30 20)))")]
        [InlineData("GEOMETRYCOLLECTION (POINT (40 10), GEOMETRYCOLLECTION (MULTILINESTRING ((10 10, 20 20))), POLYGON ((0 0, 1 0, 1 1, 0 0)))")]
        public void Should_round_trip_all_formats(string wkt)
        {
            var geometry = Geometry.FromWkt(wkt);

            geometry.ToWkt().ShouldBe(wkt);
            Geometry.FromGeoJson(geometry.ToGeoJson()).ToWkt().ShouldBe(wkt);
            Geometry.FromWkbHex(geometry.ToWkbHex()).ToWkt().ShouldBe(wkt);
            Geometry.FromWkb(geometry.ToWkb()).ToWkt().ShouldBe(wkt);
            geometry.Clone().Equals(geometry).ShouldBeTrue();
            geometry.Clone().ShouldBeOfType(geometry.GetType());
        }

        [Fact]
        public void Text_formats_should_keep_full_precision()
        {
            var random = new Random(1);
            for (var i = 0; i < 1000; i++)
            {
                var point = new Point(random.NextDouble() * 360 - 180, random.NextDouble() / 3);

                foreach (var result in new[] { Geometry.FromWkt(point.ToWkt()), Geometry.FromGeoJson(point.ToGeoJson()) })
                {
                    // exact comparison, equality of points has a tolerance
                    (((Point)result).Longitude == point.Longitude).ShouldBeTrue();
                    (((Point)result).Latitude == point.Latitude).ShouldBeTrue();
                }
            }
        }

        [Fact]
        public void Collections_should_compare_type_and_content()
        {
            var line = new LineString(new[] { new Point(1, 2), new Point(3, 4) });
            var multi = new MultiLineString(new[] { line });

            (multi == new MultiLineString(new[] { (LineString)line.Clone() })).ShouldBeTrue();
            (multi != new MultiLineString(new[] { line, line })).ShouldBeTrue();
            multi.Equals(new GeometryCollection(new Geometry[] { line })).ShouldBeFalse();
            new GeometryCollection(new Geometry[] { line }).Equals(multi).ShouldBeFalse();
            new MultiLineString().IsValid.ShouldBeFalse();
        }

        [Theory]
        [InlineData("POINT Z(1 2 3)", "POINT (1 2)")]
        [InlineData("POINT Z (1 2 3)", "POINT (1 2)")]
        [InlineData("POINTZM(1 2 3 4)", "POINT (1 2)")]
        [InlineData("point m (1 2 3)", "POINT (1 2)")]
        [InlineData("LINESTRING (1 2 3, 4 5 6)", "LINESTRING (1 2, 4 5)")]
        [InlineData("SRID=4326;POINT(1 2)", "POINT (1 2)")]
        [InlineData(" LINESTRING\t( 1 2 ,\r\n 3 4 )\n", "LINESTRING (1 2, 3 4)")]
        [InlineData("MULTIPOINT ( (1 2) , (3 4) )", "MULTIPOINT (1 2, 3 4)")]
        [InlineData("POINT (1e+1 +2)", "POINT (10 2)")]
        public void Should_read_wkt_variants(string wkt, string expected)
        {
            Geometry.FromWkt(wkt).ToWkt().ShouldBe(expected);
        }

        [Theory]
        [InlineData("POINT EMPTY", typeof(Point))]
        [InlineData("LINESTRING EMPTY", typeof(LineString))]
        [InlineData("POLYGON Z EMPTY", typeof(Polygon))]
        [InlineData("MULTIPOINT EMPTY", typeof(MultiPoint))]
        [InlineData("MULTILINESTRING EMPTY", typeof(MultiLineString))]
        [InlineData("MULTIPOLYGON empty", typeof(MultiPolygon))]
        [InlineData("GEOMETRYCOLLECTION EMPTY", typeof(GeometryCollection))]
        public void Empty_wkt_should_be_an_invalid_geometry_of_the_type(string wkt, Type type)
        {
            var geometry = Geometry.FromWkt(wkt);

            geometry.ShouldBeOfType(type);
            geometry.IsValid.ShouldBeFalse();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("POINT")]
        [InlineData("POINT (")]
        [InlineData("POINT (1")]
        [InlineData("POINT (1 2")]
        [InlineData("POINT (1 2, 3 4)")]
        [InlineData("POINT (1-2 3)")]
        [InlineData("POINT X (1 2)")]
        [InlineData("POINTS (1 2)")]
        [InlineData("LINESTRING (1 2,")]
        [InlineData("LINESTRING (1 2 3 4 5)")]
        [InlineData("POLYGON ((1 2, 3 4)")]
        [InlineData("MULTIPOINT ((1 2)")]
        [InlineData("SRID=4326 POINT (1 2)")]
        public void Malformed_wkt_should_throw_argument_exception(string wkt)
        {
            Should.Throw<ArgumentException>(() => Geometry.FromWkt(wkt));
        }

        [Theory]
        // EWKB flags: Z, M, ZM with SRID 4326
        [InlineData("0101000080 000000000000F03F 0000000000000040 0000000000000840")]
        [InlineData("0101000040 000000000000F03F 0000000000000040 0000000000000840")]
        [InlineData("01010000E0 E6100000 000000000000F03F 0000000000000040 0000000000000840 0000000000001040")]
        // ISO: 1001, 2001, 3001 and big endian 1001
        [InlineData("01E9030000 000000000000F03F 0000000000000040 0000000000000840")]
        [InlineData("01D1070000 000000000000F03F 0000000000000040 0000000000000840")]
        [InlineData("01B90B0000 000000000000F03F 0000000000000040 0000000000000840 0000000000001040")]
        [InlineData("00000003E9 3FF0000000000000 4000000000000000 4008000000000000")]
        public void Should_ignore_additional_wkb_dimensions(string hex)
        {
            Geometry.FromWkbHex(hex.Replace(" ", "")).ShouldBe(new Point(1, 2));
        }

        [Fact]
        public void Should_keep_following_points_aligned_for_wkb_with_z()
        {
            // LINESTRING Z (1 2 3, 4 5 6)
            const string hex = "010200008002000000" +
                               "000000000000F03F00000000000000400000000000000840" +
                               "000000000000104000000000000014400000000000001840";

            Geometry.FromWkbHex(hex).ToWkt().ShouldBe("LINESTRING (1 2, 4 5)");
        }

        [Fact]
        public void Invalid_wkb_should_throw()
        {
            Should.Throw<ArgumentException>(() => Geometry.FromWkb(null));
            Should.Throw<ArgumentException>(() => Geometry.FromWkb(new byte[0]));
            Should.Throw<FormatException>(() => Geometry.FromWkbHex("ZZ"));
            Should.Throw<System.IO.EndOfStreamException>(() => Geometry.FromWkbHex("0101000000000000"));
            Should.Throw<System.IO.EndOfStreamException>(() => Geometry.FromWkbHex("0000000001000000"));
        }

        [Fact]
        public void Hostile_nesting_should_throw_instead_of_overflowing_the_stack()
        {
            const int depth = 100000;
            var wkb = Enumerable.Repeat(new byte[] { 1, 7, 0, 0, 0, 1, 0, 0, 0 }, depth).SelectMany(x => x).ToArray();

            Should.Throw<ArgumentException>(() => WktReader.Read(string.Concat(Enumerable.Repeat("GEOMETRYCOLLECTION(", depth))));
            Should.Throw<ArgumentException>(() => WkbReader.Read(wkb));
            Should.Throw<ArgumentException>(() => GeoJsonReader.Read("{\"coordinates\":" + new string('[', depth)));
            Should.Throw<ArgumentException>(() => GeoJsonReader.Read("{\"x\":" + new string('[', depth)));
            Should.Throw<ArgumentException>(() => GeoJsonReader.Read(string.Concat(Enumerable.Repeat("{\"geometry\":", depth))));

            var cyclic = new Dictionary<string, object>();
            cyclic["self"] = cyclic;
            Should.Throw<ArgumentException>(() => new Feature(new Point(1, 2), cyclic).ToGeoJson());
        }
    }
}
