# Geo.Library - a 2D geospatial library for .NET

![Build Status](https://github.com/songjiahong/Geo.Library/workflows/DOTNET/badge.svg)

[![NuGet](https://img.shields.io/nuget/v/GeoLibrary.svg)](https://www.nuget.org/packages/GeoLibrary)
[![Downloads](https://img.shields.io/nuget/dt/GeoLibrary.svg)](https://www.nuget.org/packages/GeoLibrary)

Lightweight 2D geospatial library without any dependency. Read and write GeoJSON, WKT and WKB, check whether a point is inside a polygon, and calculate distance, area, bounding box and more.

It targets .NET Standard 2.0 and 2.1, so it runs on .NET Framework 4.6.1+, .NET Core 2.0+ and .NET 5+.

## Install

```
dotnet add package GeoLibrary
```

## Quick start

```csharp
using GeoLibrary.IO.GeoJson;
using GeoLibrary.IO.Wkb;
using GeoLibrary.IO.Wkt;
using GeoLibrary.Model;

// the order is always longitude, latitude
var sydney = new Point(151.2093, -33.8688);
var melbourne = new Point(144.9631, -37.8136);

double km = sydney.HaversineDistanceTo(melbourne);   // ~713 km
double bearing = sydney.BearingTo(melbourne);        // ~230 degrees
Point target = sydney.DestinationPoint(90, 10);      // 10 km to the east

// convert between formats
Geometry geometry = Geometry.FromWkt("LINESTRING (30 10, 10 30, 40 40)");
string geoJson = geometry.ToGeoJson();
string wkbHex = geometry.ToWkbHex();
```

### Is the point inside the area?

```csharp
var area = Geometry.FromWkt("POLYGON ((0 0, 10 0, 10 10, 0 10, 0 0))");

area.IsIntersects(new Point(5, 5));    // true, the same for MULTIPOLYGON
```

### Do the areas overlap?

```csharp
var zone = Geometry.FromWkt("POLYGON ((5 5, 15 5, 15 15, 5 15, 5 5))");
var route = Geometry.FromWkt("LINESTRING (-5 5, 20 5)");

area.IsIntersects(zone);     // true
area.IsIntersects(route);    // true
```

### GeoJSON features

```csharp
var collection = FeatureCollection.FromGeoJson(json);
foreach (var feature in collection.Features)
{
    var name = feature.Properties["name"];
    var box = feature.Geometry.GetEnvelope();
}

var created = new Feature(sydney, new Dictionary<string, object> { ["name"] = "Sydney" });
string featureJson = created.ToGeoJson();
```

## Geometry types and formats

`Point`, `LineString`, `Polygon`, `MultiPoint`, `MultiLineString`, `MultiPolygon` and `GeometryCollection` can be read from and written to all formats:

| Format | Read | Write |
|--------|------|-------|
| WKT, EWKT | `Geometry.FromWkt` | `ToWkt` |
| WKB, EWKB | `Geometry.FromWkb`, `Geometry.FromWkbHex` | `ToWkb`, `ToWkbHex` |
| GeoJSON | `Geometry.FromGeoJson`, `Feature.FromGeoJson`, `FeatureCollection.FromGeoJson` | `ToGeoJson` |

The library is 2D: SRID, altitude (Z) and measure (M) values are accepted when reading but not kept.

## Operations

| Operation | Supported types |
|-----------|-----------------|
| `IsIntersects` | Between all types |
| `Intersection`, `Union` | Between Point and MultiPoint |
| `GetEnvelope` | All |

`IsIntersects` is true if the geometries share at least one point: touching counts, polygons include their inside, and holes are outside. It works on planar coordinates, so geometries crossing the antimeridian should be split first.

- Point
  - `HaversineDistanceTo`: distance on the earth surface in kilometers
  - `BearingTo`: initial bearing to another point in degrees
  - `DestinationPoint`: the point at a bearing and distance
  - `DistanceTo`: Euclidean distance in degrees
  - `IsBetweenLinear`: check whether the point lies between two points
- LineString
  - `HaversineLength`: length on the earth surface in kilometers
- Polygon
  - `SphericalArea`: area on the earth surface in square kilometers
  - `Area`: planar area in square degrees
  - `CalculateCentroid`: calculate centroid of the polygon
  - `IsPointInside`: check whether a point is inside the polygon, also for MultiPolygon
- LineString and Polygon
  - `Simplify`: remove duplicate points and optionally collinear edges
- `Rotation`: convert points between the regular and a rotated pole grid

See the [changelog](https://github.com/songjiahong/Geo.Library/blob/master/CHANGELOG.md) for the changes of each version.
