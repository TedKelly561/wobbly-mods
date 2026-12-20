using System;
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

public class ObjTextureTests
{
    private const string Obj =
        "mtllib a.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nvt 0.1 0.2\nvt 0.3 0.4\nvt 0.5 0.6\nvt 0.7 0.8\n" +
        "vn 0 0 1\nusemtl atlas\nf 1/1/1 2/2/1 3/3/1 4/4/1\n";
    private const string Mtl = "newmtl atlas\nKd 1 1 1\nmap_Kd pics/atlas.png\n";

    [Fact]
    public void TexturedMaterialKeepsItsUvsAndPicture()
    {
        List<ColoredMesh> parts = ObjModel.Parse(Obj, Mtl, new Rgb(1, 1, 1));
        Assert.Single(parts);
        ColoredMesh p = parts[0];
        Assert.Equal("pics/atlas.png", p.Texture);
        Assert.Null(p.Surface);
        Assert.Equal(p.Mesh.Vertices.Count * 2, p.Uvs.Length);
        // First triangle is (1, 3, 2) after the handedness flip: uvs of corners 1, 3, 2.
        Assert.Equal(0.1f, p.Uvs[0], 4); Assert.Equal(0.2f, p.Uvs[1], 4);
        Assert.Equal(0.5f, p.Uvs[2], 4); Assert.Equal(0.6f, p.Uvs[3], 4);
        Assert.Equal(0.3f, p.Uvs[4], 4); Assert.Equal(0.4f, p.Uvs[5], 4);
        // The file's normal is used, with X negated (0 0 1 stays 0 0 1).
        Assert.Equal(1f, p.Mesh.Normals[0].Z, 4);
    }

    [Theory]
    [InlineData("map_Kd ../secret.png")]
    [InlineData("map_Kd C:/x.png")]
    [InlineData("map_Kd /etc/x.png")]
    public void PicturesOutsideTheFolderAreRefused(string line)
    {
        Assert.Empty(ObjModel.ParseTextures("newmtl a\n" + line + "\n"));
    }

    [Fact]
    public void PlainMaterialsHaveNoUvs()
    {
        List<ColoredMesh> parts = ObjModel.Parse(Obj.Replace("usemtl atlas", "usemtl wood"), "newmtl wood\nKd 1 0 0\n", new Rgb(1, 1, 1));
        Assert.Null(parts[0].Texture);
        Assert.Null(parts[0].Uvs);
        Assert.Equal("wood", parts[0].Surface);
    }

    [Fact]
    public void EveryPackModelInTheRepoReads()
    {
        string root = System.IO.Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "models", "furniture");
        int count = 0;
        foreach (string obj in System.IO.Directory.GetFiles(root, "*.obj", System.IO.SearchOption.AllDirectories))
        {
            string mtlPath = System.IO.Path.ChangeExtension(obj, ".mtl");
            string mtl = System.IO.File.Exists(mtlPath) ? System.IO.File.ReadAllText(mtlPath) : null;
            List<ColoredMesh> parts = ObjModel.Parse(System.IO.File.ReadAllText(obj), mtl, new Rgb(1, 1, 1));
            Assert.True(parts.Count > 0, obj);
            foreach (ColoredMesh p in parts)
            {
                if (p.Texture == null) continue;
                Assert.Equal(p.Mesh.Vertices.Count * 2, p.Uvs.Length);
                Assert.True(System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(obj), p.Texture)), obj + " " + p.Texture);
            }
            count++;
        }
        Assert.True(count >= 140 + 53 + 40, "only " + count + " models");
    }
}
