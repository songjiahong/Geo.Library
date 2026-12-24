using System.Collections.Generic;
using System.Linq;

namespace GeoLibrary.Model
{
    /// <summary>
    /// Collection of any geometries, and the base of the collections for one type
    /// </summary>
    public class GeometryCollection : Geometry
    {
        protected virtual GeometryCollection CreateNew()
        {
            return new GeometryCollection();
        }

        public int Count => Geometries?.Count ?? 0;

        public bool IsEmpty => Count == 0;

        public IList<Geometry> Geometries { get; private set; }

        public GeometryCollection(IEnumerable<Geometry> geometries)
        {
            Geometries = (geometries ?? new Geometry[0]).ToList();
        }

        public GeometryCollection() : this(null)
        {
        }

        public override bool IsValid => !IsEmpty && Geometries.All(x => x.IsValid);

        public Geometry this[int index] => Geometries[index];

        public override bool Equals(object obj)
        {
            if (ReferenceEquals(this, obj)) return true;

            if (!(obj is GeometryCollection other) || GetType() != other.GetType()) return false;

            if (IsValid != other.IsValid)
                return false;

            if (!IsValid)
                return true;

            return Geometries.SequenceEqual(other.Geometries);
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override Geometry Clone()
        {
            var result = CreateNew();
            foreach (var item in Geometries.Select(x => x.Clone()))
            {
                result.Geometries.Add(item);
            }

            return result;
        }
    }
}
