using System;
using System.Collections.Generic;
using GeoLibrary.Model;

namespace GeoLibrary.IO.Wkt
{
    /// <summary>
    /// Read WKT, including the EWKT SRID prefix. Z and M values are accepted but ignored since the library is 2D.
    /// </summary>
    public static class WktReader
    {
        public static Geometry Read(string wkt)
        {
            var parser = new Parser(wkt ?? string.Empty);
            return parser.ReadGeometry(0);
        }

        private struct Parser
        {
            private readonly string _text;
            private int _position;

            public Parser(string text)
            {
                _text = text;
                _position = 0;
                SkipSrid();
            }

            public Geometry ReadGeometry(int depth)
            {
                if (depth > NumberScanner.MaxDepth)
                    throw new ArgumentException("Invalid WKT! Nested too deeply");

                SkipWhiteSpaces();
                var start = _position;
                var length = ReadWord();

                if (IsType(start, length, WktTypes.Point))
                    return ReadTagged() ? ReadPoint() : new Point();
                if (IsType(start, length, WktTypes.LineString))
                    return ReadTagged() ? new LineString(ReadList(ReadCoordinate)) : new LineString();
                if (IsType(start, length, WktTypes.Polygon))
                    return ReadTagged() ? new Polygon(ReadList(ReadLineString)) : new Polygon();
                if (IsType(start, length, WktTypes.MultiPoint))
                    return ReadTagged() ? new MultiPoint(ReadList(ReadMultiPointMember)) : new MultiPoint();
                if (IsType(start, length, WktTypes.MultiLineString))
                    return ReadTagged() ? new MultiLineString(ReadList(ReadLineString)) : new MultiLineString();
                if (IsType(start, length, WktTypes.MultiPolygon))
                    return ReadTagged() ? new MultiPolygon(ReadList(ReadPolygon)) : new MultiPolygon();
                if (IsType(start, length, WktTypes.GeometryCollection))
                    return ReadTagged() ? ReadGeometryCollection(depth) : new GeometryCollection();

                throw new ArgumentException($"Not supported WKT type: {_text.Substring(start, length)}");
            }

            private delegate T ItemReader<T>(ref Parser parser);

            // Static delegates taking the parser by ref: a struct's own method group would work on a boxed copy
            private static readonly ItemReader<Point> ReadCoordinate = (ref Parser p) => p.ReadCoordinateInner();
            private static readonly ItemReader<Point> ReadMultiPointMember = (ref Parser p) => p.ReadMultiPointMemberInner();
            private static readonly ItemReader<LineString> ReadLineString =
                (ref Parser p) => p.TryReadEmpty() ? new LineString() : new LineString(p.ReadList(ReadCoordinate));
            private static readonly ItemReader<Polygon> ReadPolygon =
                (ref Parser p) => p.TryReadEmpty() ? new Polygon() : new Polygon(p.ReadList(ReadLineString));

            private List<T> ReadList<T>(ItemReader<T> readItem)
            {
                var items = new List<T>();
                VerifyChar('(');
                while (true)
                {
                    items.Add(readItem(ref this));
                    if (EndOfList())
                        return items;
                }
            }

            private GeometryCollection ReadGeometryCollection(int depth)
            {
                var geometries = new List<Geometry>();
                VerifyChar('(');
                while (true)
                {
                    geometries.Add(ReadGeometry(depth + 1));
                    if (EndOfList())
                        return new GeometryCollection(geometries);
                }
            }

            private Point ReadPoint()
            {
                VerifyChar('(');
                var point = ReadCoordinateInner();
                VerifyChar(')');

                return point;
            }

            /// <summary>
            /// Both MULTIPOINT ((1 2), (3 4)) and MULTIPOINT (1 2, 3 4) are widely used
            /// </summary>
            private Point ReadMultiPointMemberInner()
            {
                if (TryReadEmpty())
                    return new Point();

                return Peek() == '(' ? ReadPoint() : ReadCoordinateInner();
            }

            private Point ReadCoordinateInner()
            {
                SkipWhiteSpaces();
                var longitude = NumberScanner.ReadDouble(_text, ref _position);
                SkipWhiteSpaces();
                var latitude = NumberScanner.ReadDouble(_text, ref _position);

                // ignore Z and M
                for (var i = 0; i < 2; i++)
                {
                    SkipWhiteSpaces();
                    if (_position == _text.Length || NumberScanner.IsNumberChar(_text[_position]) == false)
                        break;

                    NumberScanner.ReadDouble(_text, ref _position);
                }

                return new Point(longitude, latitude);
            }

            private bool EndOfList()
            {
                if (Peek() == ')')
                {
                    _position++;
                    return true;
                }

                VerifyChar(',');
                return false;
            }

            /// <summary>
            /// Consume the optional dimension after the type
            /// </summary>
            /// <returns>false if the geometry is EMPTY, true if its content follows</returns>
            private bool ReadTagged()
            {
                if (TryReadEmpty())
                    return false;

                SkipWhiteSpaces();
                var start = _position;
                var length = ReadWord();
                if (length > 0 && !Matches(start, length, "Z") && !Matches(start, length, "M") && !Matches(start, length, "ZM"))
                    throw new ArgumentException($"Invalid WKT! Unexpected '{_text.Substring(start, length)}' at position {start}");

                return TryReadEmpty() == false;
            }

            private bool TryReadEmpty()
            {
                SkipWhiteSpaces();
                var start = _position;
                if (Matches(start, ReadWord(), "EMPTY"))
                    return true;

                _position = start;
                return false;
            }

            private int ReadWord()
            {
                var start = _position;
                while (_position < _text.Length && (uint)((_text[_position] | 0x20) - 'a') <= 'z' - 'a')
                {
                    _position++;
                }

                return _position - start;
            }

            /// <summary>
            /// Match the type, optionally with the dimension attached such as POINTZ
            /// </summary>
            private bool IsType(int start, int length, string type)
            {
                if (length < type.Length || Matches(start, type.Length, type) == false)
                    return false;

                var suffix = start + type.Length;
                var suffixLength = length - type.Length;
                return suffixLength == 0
                       || Matches(suffix, suffixLength, "Z")
                       || Matches(suffix, suffixLength, "M")
                       || Matches(suffix, suffixLength, "ZM");
            }

            private bool Matches(int start, int length, string word)
            {
                return length == word.Length && string.Compare(_text, start, word, 0, length, StringComparison.OrdinalIgnoreCase) == 0;
            }

            private void SkipSrid()
            {
                SkipWhiteSpaces();
                if (string.Compare(_text, _position, "SRID=", 0, 5, StringComparison.OrdinalIgnoreCase) != 0)
                    return;

                var end = _text.IndexOf(';', _position);
                if (end < 0)
                    throw new ArgumentException("Invalid WKT! Expect ';' after SRID");

                _position = end + 1;
            }

            private void SkipWhiteSpaces()
            {
                var text = _text;
                var position = _position;
                while (position < text.Length && (text[position] == ' ' || char.IsWhiteSpace(text[position])))
                {
                    position++;
                }

                _position = position;
            }

            /// <summary>
            /// The next character after white spaces, '\0' at the end of the text
            /// </summary>
            private char Peek()
            {
                SkipWhiteSpaces();
                return _position < _text.Length ? _text[_position] : '\0';
            }

            private void VerifyChar(char expected)
            {
                var actual = Peek();
                if (_position == _text.Length)
                    throw new ArgumentException($"Invalid WKT! Expect '{expected}' but reached the end");
                if (actual != expected)
                    throw new ArgumentException($"Invalid WKT! Expect '{expected}' but '{actual}' at position {_position}");

                _position++;
            }
        }
    }
}
