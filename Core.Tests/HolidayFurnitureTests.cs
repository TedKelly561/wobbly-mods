using System;
using System.Collections.Generic;
using WobblyMods.Core.Shapes;
using Xunit;

public class HolidayFurnitureTests
{
    public static IEnumerable<object[]> AllIds()
    {
        foreach (string id in HolidayFurniture.Ids) yield return new object[] { id };
    }

    private static void Bounds(List<ColoredMesh> parts, out V3 min, out V3 max)
    {
        min = parts[0].Mesh.Min; max = parts[0].Mesh.Max;
        foreach (ColoredMesh p in parts)
        {
            V3 a = p.Mesh.Min, b = p.Mesh.Max;
            min = new V3(Math.Min(min.X, a.X), Math.Min(min.Y, a.Y), Math.Min(min.Z, a.Z));
            max = new V3(Math.Max(max.X, b.X), Math.Max(max.Y, b.Y), Math.Max(max.Z, b.Z));
        }
    }

    [Theory, MemberData(nameof(AllIds))]
    public void StandsOnTheFloorCenteredAndSensiblySized(string id)
    {
        List<ColoredMesh> parts = HolidayFurniture.Build(id);
        Assert.NotEmpty(parts);
        V3 min, max;
        Bounds(parts, out min, out max);
        Assert.Equal(0f, min.Y, 3);
        Assert.Equal(0f, min.X + max.X, 2);
        Assert.Equal(0f, min.Z + max.Z, 2);
        Assert.InRange(max.Y, 0.1f, 2.0f);
        Assert.InRange(max.X - min.X, 0.2f, 1.7f);
        Assert.InRange(max.Z - min.Z, 0.2f, 1.7f);
    }

    [Theory, MemberData(nameof(AllIds))]
    public void MeshesAreValid(string id)
    {
        foreach (ColoredMesh p in HolidayFurniture.Build(id))
        {
            ShapeMesh m = p.Mesh;
            Assert.Equal(m.Vertices.Count, m.Normals.Count);
            Assert.Equal(0, m.Triangles.Count % 3);
            foreach (int i in m.Triangles) Assert.InRange(i, 0, m.Vertices.Count - 1);
            foreach (V3 n in m.Normals) Assert.InRange(n.Length, 0.999f, 1.001f);
        }
    }

    [Theory, MemberData(nameof(AllIds))]
    public void HasANameAndIsDeterministic(string id)
    {
        Assert.NotEqual(id, HolidayFurniture.NiceName(id));
        List<ColoredMesh> a = HolidayFurniture.Build(id), b = HolidayFurniture.Build(id);
        Assert.Equal(a.Count, b.Count);
    }

    [Fact]
    public void UnknownIdThrows()
    {
        Assert.Throws<ArgumentException>(() => HolidayFurniture.Build("sled"));
    }

    [Fact]
    public void TheSnowmansCarrotNosePointsFrontward()
    {
        // The nose is the one orange part that sticks out furthest toward +Z (front).
        List<ColoredMesh> parts = HolidayFurniture.Build("snowman");
        float noseFront = float.MinValue, restFront = float.MinValue;
        foreach (ColoredMesh p in parts)
        {
            bool isNose = p.Color.Equals(SkylarFurniture.Orange) && p.Mesh.Max.Y - p.Mesh.Min.Y < 0.1f && p.Mesh.Max.Z - p.Mesh.Min.Z > 0.2f;
            if (isNose) noseFront = Math.Max(noseFront, p.Mesh.Max.Z);
            else restFront = Math.Max(restFront, p.Mesh.Max.Z);
        }
        Assert.True(noseFront > restFront, "nose should poke out in front of the snowman");
    }
}
