using GeoLibrary.Model;
using GeoLibrary.Operation;
using Shouldly;
using Xunit;

namespace GeoLibrary.Unit.Operation.Facts
{
    public class RotationFacts
    {
        [Fact]
        public void Should_rotate_points()
        {
            var vNorthPole = new Point(-162, 39.25);
            var vSouthPole = Rotation.GetAntipode(vNorthPole);

            var rotation = new Rotation(vSouthPole, Rotation.Mode.ToRotated);
            var regularPoint1 = new Point(100, 50);
            var regularPoint2 = new Point(120, 60);

            var rotatedPoint1 = rotation.Convert(regularPoint1);
            var rotatedPoint2 = rotation.Convert(regularPoint2);

            regularPoint1.IsIntersects(rotatedPoint1).ShouldBeFalse();
            regularPoint2.IsIntersects(rotatedPoint2).ShouldBeFalse();
        }
    }
}
