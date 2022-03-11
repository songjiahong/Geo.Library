using GeoLibrary.Model;
using GeoLibrary.Operation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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

            //regularPoint1.IsIntersects(regularPoint1).ShouldBeFalse();
            //regularPoint2.IsIntersects(regularPoint2).ShouldBeFalse();            
        }
    }
}
