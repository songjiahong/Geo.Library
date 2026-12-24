using System;
using System.Collections.Generic;
using GeoLibrary.IO.GeoJson;
using GeoLibrary.Model;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.IO.Facts.GeoJson
{
    public class FeatureFacts
    {
        [Theory]
        [InlineData("{\"type\":\"Point\",\"coordinates\":[1,2,3]}")]
        [InlineData("{\"type\":\"Point\",\"bbox\":[1,2,1,2],\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Point\",\"crs\":{\"type\":\"name\",\"properties\":{\"name\":\"EPSG:4326\"}},\"coordinates\":[1,2]}")]
        [InlineData("{\"coordinates\":[1.0,2e+0],\"other\":[true,false,null,\"a\\\"b\",{}],\"type\":\"Point\"}")]
        public void Should_ignore_additional_content(string json)
        {
            GeoJsonReader.Read(json).ShouldBe(new Point(1, 2));
        }

        [Theory]
        [InlineData("")]
        [InlineData("null")]
        [InlineData("[]")]
        [InlineData("{}")]
        [InlineData("{\"type\":1,\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Circle\",\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Point\",\"coordinates\":null}")]
        [InlineData("{\"type\":\"Point\",\"coordinates\":[1]}")]
        [InlineData("{\"type\":\"Point\",\"coordinates\":[1,\"2\"]}")]
        [InlineData("{\"type\":\"Point\",\"coordinates\":[[1,2]]}")]
        [InlineData("{\"type\":\"LineString\",\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Polygon\",\"coordinates\":[[1,2],[3,4]]}")]
        [InlineData("{\"type\":\"LineString\",\"coordinates\":[[1,2],[[3,4]]]}")]
        [InlineData("{\"type\":\"GeometryCollection\",\"geometries\":[1]}")]
        [InlineData("{\"type\":\"Feature\",\"geometry\":1}")]
        [InlineData("{\"type\":\"Point\",\"x\":\"\\u12\",\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Point\",\"x\":tru,\"coordinates\":[1,2]}")]
        [InlineData("{\"type\":\"Point\",\"x\":\"abc\\")]
        public void Malformed_json_should_throw_argument_exception(string json)
        {
            Should.Throw<ArgumentException>(() => GeoJsonReader.Read(json));
        }

        [Fact]
        public void Should_read_feature_collection()
        {
            // the sample in issue 20, shortened
            const string json = @"{
                ""type"": ""FeatureCollection"",
                ""features"": [
                    {
                        ""type"": ""Feature"",
                        ""properties"": {},
                        ""geometry"": {
                            ""coordinates"": [[
                                [2.29020099396908, 48.87712456539657],
                                [2.287096021365386, 48.87263181816533],
                                [2.3020826891323622, 48.87298580683219],
                                [2.29020099396908, 48.87712456539657]
                            ]],
                            ""type"": ""Polygon""
                        }
                    },
                    { ""type"": ""Feature"", ""properties"": null, ""geometry"": null }
                ]
            }";

            var collection = FeatureCollection.FromGeoJson(json);

            collection.Features.Count.ShouldBe(2);
            collection.Features[0].Geometry.ShouldBeOfType<Polygon>().IsValid.ShouldBeTrue();
            collection.Features[1].Geometry.ShouldBeNull();
            collection.Features[1].Properties.ShouldBeEmpty();
            Should.Throw<ArgumentException>(() => Geometry.FromGeoJson(json)).Message.ShouldContain("FeatureCollection.FromGeoJson");
        }

        [Fact]
        public void Should_read_properties()
        {
            const string json = @"{
                ""type"": ""Feature"", ""id"": 9007199254740993,
                ""geometry"": { ""type"": ""Point"", ""coordinates"": [1, 2] },
                ""properties"": {
                    ""name"": ""\u60a8\n\""x\"""", ""ratio"": 1.5, ""on"": true, ""none"": null,
                    ""coordinates"": ""free text"", ""list"": [1, ""a""], ""nested"": { ""type"": ""x"" }
                }
            }";

            var feature = Feature.FromGeoJson(json);

            feature.Id.ShouldBe(9007199254740993L);
            feature.Geometry.ShouldBe(new Point(1, 2));
            feature.Properties["name"].ShouldBe("\u60a8\n\"x\"");
            feature.Properties["ratio"].ShouldBe(1.5);
            feature.Properties["on"].ShouldBe(true);
            feature.Properties["none"].ShouldBeNull();
            feature.Properties["coordinates"].ShouldBe("free text");
            feature.Properties["list"].ShouldBeOfType<List<object>>().ShouldBe(new object[] { 1L, "a" });
            feature.Properties["nested"].ShouldBeOfType<Dictionary<string, object>>()["type"].ShouldBe("x");
            Geometry.FromGeoJson(json).ShouldBe(new Point(1, 2));
        }

        [Fact]
        public void Should_write_features()
        {
            var feature = new Feature(new Point(1, 2), new Dictionary<string, object>
            {
                ["text"] = "a\"\\\n",
                ["number"] = 1.5m,
                ["list"] = new[] { 1, 2 },
                ["nested"] = new Dictionary<string, object> { ["on"] = false },
                ["day"] = DayOfWeek.Monday
            })
            {
                Id = "x"
            };

            const string expected = "{\"type\": \"Feature\",\"geometry\": {\"type\": \"Point\",\"coordinates\": [1, 2]}, " +
                                    "\"properties\": {\"text\": \"a\\\"\\\\\\u000a\", \"number\": 1.5, \"list\": [1, 2], " +
                                    "\"nested\": {\"on\": false}, \"day\": \"Monday\"}, \"id\": \"x\"}";
            feature.ToGeoJson().ShouldBe(expected);

            var collection = new FeatureCollection(new[] { feature, new Feature() });
            var json = collection.ToGeoJson();
            json.ShouldBe("{\"type\": \"FeatureCollection\",\"features\": [" + expected +
                          ", {\"type\": \"Feature\",\"geometry\": null, \"properties\": {}}]}");
            FeatureCollection.FromGeoJson(json).ToGeoJson().ShouldBe(json);
        }

        [Fact]
        public void Unsupported_values_should_throw()
        {
            Should.Throw<ArgumentException>(() => WithProperty(double.NaN).ToGeoJson());
            Should.Throw<ArgumentException>(() => WithProperty(new object()).ToGeoJson());
            Should.Throw<ArgumentException>(() => WithProperty(new Dictionary<int, int>()).ToGeoJson());
            Should.Throw<ArgumentException>(() => new Feature(new Point()).ToGeoJson());
        }

        private static Feature WithProperty(object value)
        {
            return new Feature(new Point(1, 2), new Dictionary<string, object> { ["x"] = value });
        }
    }
}
