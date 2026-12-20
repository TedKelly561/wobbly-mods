using System.Collections.Generic;
using WobblyMods.Core.Shapes;
using Xunit;

public class SurfacesTests
{
    [Theory]
    [InlineData("wood", "wood")]
    [InlineData("woodDark", "wood")]
    [InlineData("carpet", "fabric")]
    [InlineData("carpetBlue", "fabric")]
    [InlineData("carpetWhite", "fabric")]
    [InlineData("metalDark", "metal")]
    [InlineData("metal", "metal")]
    [InlineData("plant", "leaves")]
    [InlineData("fur", "fur")]
    [InlineData("_defaultMat", "plastic")]
    public void KenneyMaterialNamesGetASurface(string material, string expected)
    {
        Assert.Equal(expected, Surfaces.ForMaterial(material));
    }

    [Theory]
    [InlineData("glass")]
    [InlineData("lamp")]
    [InlineData("somethingElse")]
    [InlineData("")]
    [InlineData(null)]
    public void GlassLampsAndUnknownNamesStayPlain(string material)
    {
        Assert.Null(Surfaces.ForMaterial(material));
    }

    [Fact]
    public void EverySurfaceHasAPositiveTileSize()
    {
        foreach (string s in Surfaces.All)
        {
            Assert.True(Surfaces.IsKnown(s));
            Assert.True(Surfaces.TileSize(s) > 0f);
        }
        Assert.False(Surfaces.IsKnown("glass"));
        Assert.False(Surfaces.IsKnown(null));
    }

    [Fact]
    public void BoxUvsUseTheTwoAxesAcrossEachSide()
    {
        var mesh = new ShapeMesh();
        mesh.AddVertex(new V3(0.2f, 0.5f, 0.4f), new V3(0f, 1f, 0f));   // top: x, z
        mesh.AddVertex(new V3(0.2f, 0.5f, 0.4f), new V3(1f, 0f, 0f));   // side: z, y
        mesh.AddVertex(new V3(0.2f, 0.5f, 0.4f), new V3(0f, 0f, -1f));  // back: x, y
        float[] uv = Surfaces.BoxUvs(mesh, 0.5f);
        Assert.Equal(6, uv.Length);
        Assert.Equal(0.4f, uv[0], 4); Assert.Equal(0.8f, uv[1], 4);
        Assert.Equal(0.8f, uv[2], 4); Assert.Equal(1.0f, uv[3], 4);
        Assert.Equal(0.4f, uv[4], 4); Assert.Equal(1.0f, uv[5], 4);
    }

    [Fact]
    public void ObjPartsKeepTheirSurface()
    {
        string obj = "v 0 0 0\nv 1 0 0\nv 1 1 0\nusemtl woodDark\nf 1 2 3\nusemtl glass\nf 1 3 2\n";
        List<ColoredMesh> parts = ObjModel.Parse(obj, null, new Rgb(1, 2, 3));
        Assert.Equal("wood", parts[0].Surface);
        Assert.Null(parts[1].Surface);
    }

    [Fact]
    public void EverySkylarPieceHasTexturedParts()
    {
        foreach (string id in SkylarFurniture.Ids)
        {
            bool any = false;
            foreach (ColoredMesh part in SkylarFurniture.Build(id))
            {
                if (part.Surface != null) { Assert.True(Surfaces.IsKnown(part.Surface), id + ": " + part.Surface); any = true; }
            }
            Assert.True(any, id + " has no textured part");
        }
    }
}
