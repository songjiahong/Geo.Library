using System.Collections.Generic;
using System.Linq;

namespace GeoLibrary.Model
{
    public class MultiLineString : GeometryCollection
    {
        public MultiLineString(IEnumerable<LineString> lineStrings) : base(lineStrings)
        {
        }

        public MultiLineString() : this(null)
        {
        }

        public override bool IsValid => base.IsValid && Geometries.All(x => x is LineString);

        public override bool Equals(object obj)
        {
            return base.Equals(obj);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public static bool operator ==(MultiLineString left, MultiLineString right)
        {
            return left?.Equals(right) ?? ReferenceEquals(right, null);
        }

        public static bool operator !=(MultiLineString left, MultiLineString right)
        {
            return !(left == right);
        }

        protected override GeometryCollection CreateNew()
        {
            return new MultiLineString();
        }
    }
}
