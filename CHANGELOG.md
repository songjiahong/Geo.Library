# Changelog

## 1.4.0

### Added

- `MultiLineString` and `GeometryCollection`, so all GeoJSON/WKT/WKB geometry types are supported
- `Feature` and `FeatureCollection` with properties and id ([#20](https://github.com/songjiahong/Geo.Library/issues/20)). `Geometry.FromGeoJson` returns the geometry of a `Feature`
- `Geometry.FromWkb(byte[])`
- `GetEnvelope` for the bounding box of any geometry
- `BearingTo`, `DestinationPoint`, `LineString.HaversineLength` and `Polygon.SphericalArea`
- `IsIntersects` between all geometry types, including polygon with polygon and line string
- WKT: `EMPTY`, Z/M values, the EWKT `SRID=...;` prefix, tabs and line breaks
- The package contains the readme, API documentation and debug symbols

### Fixed

- Points up to several meters outside of a small polygon were treated as inside, since the tolerance of the border depended on the length of the edge. It is always 1e-8 degrees (about 1 mm) now
- `IsBetweenLinear` and `Simplify(true)` treated small corners as collinear for the same reason
- WKB with Z or M values was read into wrong coordinates (EWKB) or rejected (ISO). The additional values are ignored now
- GeoJSON with altitudes, `bbox`, `crs` or any other additional member was rejected
- GeoJSON and WKT numbers like `1e+1` were rejected
- `Polygon.Area` and `CalculateCentroid` added holes instead of subtracting them if they have the same direction as the outer ring
- Coordinates lost precision when written as WKT or GeoJSON on .NET Framework
- `HaversineDistanceTo` could return NaN for opposite points

### Changed

- Malformed WKT and GeoJSON always throw `ArgumentException`. Before, a few cases threw `IndexOutOfRangeException` or `FormatException`, or returned null or an empty geometry when the coordinates didn't match the type
- An unclosed WKT point such as `POINT (1 2` is rejected on all platforms
