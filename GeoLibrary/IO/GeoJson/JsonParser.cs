using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GeoLibrary.Model;

namespace GeoLibrary.IO.GeoJson
{
    /// <summary>
    /// Minimal json parser, so that the library doesn't depend on any json package.
    /// Objects are Dictionary, arrays are List, integers are long, other numbers are double.
    /// </summary>
    internal struct JsonParser
    {
        private const string InvalidJson = "Invalid json object!";

        private readonly string _text;
        private int _position;

        private JsonParser(string text)
        {
            _text = text;
            _position = 0;
        }

        /// <summary>
        /// Parse a GeoJSON object. Its coordinates are Point, or List of Point / List for the nested ones.
        /// </summary>
        public static Dictionary<string, object> ParseGeoJson(string json)
        {
            if (json == null)
                throw new ArgumentNullException(nameof(json));

            var parser = new JsonParser(json);
            if (parser.Peek() != '{')
                throw new ArgumentException(InvalidJson);

            return parser.ReadObject(true, 0);
        }

        /// <param name="isGeoJson">true for a GeoJSON object, false for free content such as properties</param>
        /// <param name="depth">Current nesting depth</param>
        private Dictionary<string, object> ReadObject(bool isGeoJson, int depth)
        {
            VerifyDepth(depth);
            _position++;

            var members = new Dictionary<string, object>();
            if (Peek() == '}')
            {
                _position++;
                return members;
            }

            while (true)
            {
                Verify('"');
                var name = ReadString();
                Verify(':');

                if (isGeoJson && name == GeoJsonTypes.Coordinates)
                    members[name] = ReadCoordinates(depth + 1);
                else
                    members[name] = ReadValue(isGeoJson && IsGeoJsonMember(name), depth + 1);

                if (Peek() == '}')
                {
                    _position++;
                    return members;
                }

                Verify(',');
            }
        }

        private static bool IsGeoJsonMember(string name)
        {
            return name == GeoJsonTypes.Geometry || name == GeoJsonTypes.Geometries || name == GeoJsonTypes.Features;
        }

        private object ReadValue(bool isGeoJson, int depth)
        {
            switch (Peek())
            {
                case '{':
                    return ReadObject(isGeoJson, depth);
                case '[':
                    return ReadArray(isGeoJson, depth);
                case '"':
                    _position++;
                    return ReadString();
                case 't':
                    ReadLiteral("true");
                    return true;
                case 'f':
                    ReadLiteral("false");
                    return false;
                case 'n':
                    ReadLiteral("null");
                    return null;
                default:
                    return ReadNumber();
            }
        }

        private List<object> ReadArray(bool isGeoJson, int depth)
        {
            VerifyDepth(depth);
            _position++;

            var items = new List<object>();
            if (Peek() == ']')
            {
                _position++;
                return items;
            }

            while (true)
            {
                items.Add(ReadValue(isGeoJson, depth + 1));
                if (EndOfArray())
                    return items;
            }
        }

        private object ReadCoordinates(int depth)
        {
            VerifyDepth(depth);
            if (Peek() == 'n')
            {
                ReadLiteral("null");
                return null;
            }

            Verify('[');
            var next = Peek();
            if (next == ']')
            {
                _position++;
                return new List<object>();
            }

            if (next != '[')
                return ReadPoint();

            var items = new List<object>();
            while (true)
            {
                items.Add(ReadCoordinates(depth + 1));
                if (EndOfArray())
                    return items;
            }
        }

        private Point ReadPoint()
        {
            var longitude = ReadDouble();
            Verify(',');
            var latitude = ReadDouble();

            // ignore altitude and any additional elements
            while (EndOfArray() == false)
            {
                ReadDouble();
            }

            return new Point(longitude, latitude);
        }

        private double ReadDouble()
        {
            Peek();
            return NumberScanner.ReadDouble(_text, ref _position);
        }

        private object ReadNumber()
        {
            var start = _position;
            var number = ReadDouble();

            // keep integers exact, double is not enough for big ids
            if (long.TryParse(_text.Substring(start, _position - start), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var integer))
                return integer;

            return number;
        }

        private string ReadString()
        {
            var start = _position;
            while (_position < _text.Length && _text[_position] != '"' && _text[_position] != '\\')
            {
                _position++;
            }

            if (_position < _text.Length && _text[_position] == '"')
                return _text.Substring(start, _position++ - start);

            var builder = new StringBuilder(_text, start, _position - start, 0);
            while (_position < _text.Length)
            {
                var ch = _text[_position++];
                if (ch == '"')
                    return builder.ToString();

                builder.Append(ch == '\\' ? ReadEscaped() : ch);
            }

            throw new ArgumentException(InvalidJson);
        }

        private char ReadEscaped()
        {
            if (_position == _text.Length)
                throw new ArgumentException(InvalidJson);

            var ch = _text[_position++];
            switch (ch)
            {
                case '"':
                case '\\':
                case '/':
                    return ch;
                case 'b':
                    return '\b';
                case 'f':
                    return '\f';
                case 'n':
                    return '\n';
                case 'r':
                    return '\r';
                case 't':
                    return '\t';
                case 'u':
                    if (_position + 4 <= _text.Length &&
                        ushort.TryParse(_text.Substring(_position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
                    {
                        _position += 4;
                        return (char)code;
                    }
                    break;
            }

            throw new ArgumentException($"Invalid json! Invalid escape sequence at position {_position - 1}");
        }

        private void ReadLiteral(string literal)
        {
            if (string.CompareOrdinal(_text, _position, literal, 0, literal.Length) != 0)
                throw new ArgumentException($"Invalid json! Unexpected value at position {_position}");

            _position += literal.Length;
        }

        private bool EndOfArray()
        {
            if (Peek() == ']')
            {
                _position++;
                return true;
            }

            Verify(',');
            return false;
        }

        /// <summary>
        /// Skip white spaces and return the next character without consuming it
        /// </summary>
        private char Peek()
        {
            for (; _position < _text.Length; _position++)
            {
                var ch = _text[_position];
                if (ch != ' ' && ch != '\t' && ch != '\n' && ch != '\r' && ch != '\b' && ch != '\f')
                    return ch;
            }

            throw new ArgumentException(InvalidJson);
        }

        private void Verify(char expected)
        {
            var actual = Peek();
            if (actual != expected)
                throw new ArgumentException($"Invalid json! Expect '{expected}' but '{actual}' at position {_position}");

            _position++;
        }

        private static void VerifyDepth(int depth)
        {
            if (depth > NumberScanner.MaxDepth)
                throw new ArgumentException("Invalid json! Nested too deeply");
        }
    }
}
