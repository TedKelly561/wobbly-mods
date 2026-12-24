using System;
using System.Collections.Generic;

namespace WobblyMods.Core.Shapes
{
    /// <summary>
    /// Snow and holiday pieces for Skylar's house, made in code like <see cref="SkylarFurniture"/>: a snowman, a
    /// holiday tree, a pile of presents, a snow pile and a little snow cat. Her colors (orange and
    /// green) lead. Sizes are in meters for a Wobbly (about 1.4 tall). Every piece stands on y = 0, centered on X
    /// and Z, front toward +Z.
    /// </summary>
    public static class HolidayFurniture
    {
        public static readonly string[] Ids = { "snowman", "holidaytree", "presents", "snowpile", "snowcat" };

        private static readonly Rgb Snow = new Rgb(245, 248, 255);
        private static readonly Rgb Orange = SkylarFurniture.Orange;
        private static readonly Rgb Green = SkylarFurniture.Green;
        private static readonly Rgb DarkGreen = new Rgb(30, 110, 50);
        private static readonly Rgb Red = new Rgb(215, 40, 40);
        private static readonly Rgb Gold = new Rgb(255, 205, 40);
        private static readonly Rgb Brown = new Rgb(110, 70, 40);
        private static readonly Rgb Black = SkylarFurniture.Black;
        private static readonly V3 One = new V3(1f, 1f, 1f);

        public static string NiceName(string id)
        {
            switch (id)
            {
                case "snowman": return "Snowman";
                case "holidaytree": return "Holiday tree";
                case "presents": return "Presents";
                case "snowpile": return "Snow pile";
                case "snowcat": return "Snow cat";
                default: return id;
            }
        }

        public static List<ColoredMesh> Build(string id)
        {
            var p = new List<ColoredMesh>();
            switch (id)
            {
                case "snowman": Snowman(p); break;
                case "holidaytree": HolidayTree(p); break;
                case "presents": Presents(p); break;
                case "snowpile": SnowPile(p); break;
                case "snowcat": SnowCat(p); break;
                default: throw new ArgumentException("Unknown holiday id: " + id, nameof(id));
            }
            return OnTheFloor(p);
        }

        private static void Snowman(List<ColoredMesh> p)
        {
            p.Add(Blob(Snow, 0.4f, 0.36f, 0.4f, 0f, 0.36f, 0f));
            p.Add(Blob(Snow, 0.3f, 0.28f, 0.3f, 0f, 0.86f, 0f));
            p.Add(Blob(Snow, 0.22f, 0.21f, 0.22f, 0f, 1.25f, 0f));
            // Carrot nose (a cone lying toward +Z), two coal eyes, a green scarf and an orange hat.
            ShapeMesh nose = Shapes.Cone(0.04f, 0.24f, 10).Transformed(One, 0f, 90f, new V3(0f, 1.25f, 0.18f));
            p.Add(new ColoredMesh(nose, Orange));
            p.Add(Blob(Black, 0.03f, 0.03f, 0.03f, -0.08f, 1.31f, 0.19f));
            p.Add(Blob(Black, 0.03f, 0.03f, 0.03f, 0.08f, 1.31f, 0.19f));
            p.Add(Post(Green, 0.27f, 0.07f, 0f, 1.04f, 0f, Surfaces.Fabric));
            p.Add(Post(Orange, 0.2f, 0.04f, 0f, 1.42f, 0f));
            p.Add(Post(Orange, 0.13f, 0.2f, 0f, 1.45f, 0f));
            // Stick arms.
            p.Add(Box(Brown, 0.5f, 0.03f, 0.03f, -0.42f, 0.9f, 0f, Surfaces.Wood));
            p.Add(Box(Brown, 0.5f, 0.03f, 0.03f, 0.42f, 0.9f, 0f, Surfaces.Wood));
        }

        private static void HolidayTree(List<ColoredMesh> p)
        {
            p.Add(Post(Brown, 0.1f, 0.25f, 0f, 0f, 0f, Surfaces.Wood));
            p.Add(Cone(DarkGreen, 0.62f, 0.7f, 0.2f));
            p.Add(Cone(Green, 0.48f, 0.6f, 0.58f));
            p.Add(Cone(DarkGreen, 0.34f, 0.5f, 0.92f));
            p.Add(Blob(Gold, 0.09f, 0.09f, 0.09f, 0f, 1.45f, 0f));
            // Ornaments: orange and red balls around the layers.
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3.0;
                float x = (float)Math.Cos(a), z = (float)Math.Sin(a);
                p.Add(Blob(i % 2 == 0 ? Orange : Red, 0.06f, 0.06f, 0.06f, 0.4f * x, 0.4f, 0.4f * z));
                p.Add(Blob(i % 2 == 0 ? Red : Gold, 0.05f, 0.05f, 0.05f, 0.26f * x, 0.8f, 0.26f * z));
            }
        }

        private static void Presents(List<ColoredMesh> p)
        {
            Gift(p, Orange, Green, 0.5f, 0.4f, 0.5f, -0.3f, 0f, 0f);
            Gift(p, Green, Orange, 0.4f, 0.3f, 0.4f, 0.28f, 0f, 0.1f);
            Gift(p, Red, Gold, 0.3f, 0.25f, 0.3f, -0.25f, 0.4f, 0f);
        }

        private static void Gift(List<ColoredMesh> p, Rgb box, Rgb ribbon, float w, float h, float d, float x, float y, float z)
        {
            p.Add(Box(box, w, h, d, x, y + h / 2f, z));
            p.Add(Box(ribbon, w + 0.02f, h + 0.02f, 0.06f, x, y + h / 2f, z));
            p.Add(Box(ribbon, 0.06f, h + 0.02f, d + 0.02f, x, y + h / 2f, z));
            p.Add(Blob(ribbon, 0.08f, 0.04f, 0.05f, x, y + h + 0.03f, z));
        }

        private static void SnowPile(List<ColoredMesh> p)
        {
            p.Add(Blob(Snow, 0.7f, 0.3f, 0.6f, 0f, 0.1f, 0f));
            p.Add(Blob(Snow, 0.4f, 0.25f, 0.4f, 0.3f, 0.2f, -0.1f));
            p.Add(Blob(Snow, 0.3f, 0.2f, 0.3f, -0.35f, 0.18f, 0.2f));
        }

        private static void SnowCat(List<ColoredMesh> p)
        {
            // A little cat made of snow (Skylar loves cats): body, head, two ears, a tail, orange scarf.
            p.Add(Blob(Snow, 0.3f, 0.26f, 0.4f, 0f, 0.26f, 0f));
            p.Add(Blob(Snow, 0.22f, 0.2f, 0.2f, 0f, 0.62f, 0.3f));
            p.Add(new ColoredMesh(Shapes.Cone(0.07f, 0.14f, 8).Transformed(One, 0f, 0f, new V3(-0.12f, 0.76f, 0.3f)), Snow));
            p.Add(new ColoredMesh(Shapes.Cone(0.07f, 0.14f, 8).Transformed(One, 0f, 0f, new V3(0.12f, 0.76f, 0.3f)), Snow));
            p.Add(Blob(Snow, 0.07f, 0.07f, 0.28f, 0f, 0.4f, -0.46f));
            p.Add(Blob(Black, 0.025f, 0.025f, 0.025f, -0.08f, 0.66f, 0.49f));
            p.Add(Blob(Black, 0.025f, 0.025f, 0.025f, 0.08f, 0.66f, 0.49f));
            p.Add(Post(Orange, 0.17f, 0.06f, 0f, 0.46f, 0.3f, Surfaces.Fabric));
        }

        // ---- Building blocks (same idea as SkylarFurniture) ----

        private static ColoredMesh Cone(Rgb color, float radius, float height, float y)
        {
            return new ColoredMesh(Shapes.Cone(radius, height, 16).Transformed(One, 0f, 0f, new V3(0f, y, 0f)), color, Surfaces.Leaves);
        }

        private static ColoredMesh Box(Rgb color, float w, float h, float d, float cx, float cy, float cz, string surface = null)
        {
            var outline = new List<V3>
            {
                new V3(-w / 2f, -h / 2f, 0f), new V3(w / 2f, -h / 2f, 0f), new V3(w / 2f, h / 2f, 0f), new V3(-w / 2f, h / 2f, 0f)
            };
            return new ColoredMesh(Shapes.Extrude(outline, d).Transformed(One, 0f, 0f, new V3(cx, cy, cz)), color, surface);
        }

        private static ColoredMesh Post(Rgb color, float radius, float height, float x, float y, float z, string surface = null)
        {
            return new ColoredMesh(Shapes.Cylinder(radius, height, 16).Transformed(One, 0f, 0f, new V3(x, y, z)), color, surface);
        }

        private static ColoredMesh Blob(Rgb color, float rx, float ry, float rz, float x, float y, float z, string surface = null)
        {
            return new ColoredMesh(Shapes.Ellipsoid(new V3(rx, ry, rz), 18, 10).Transformed(One, 0f, 0f, new V3(x, y, z)), color, surface);
        }

        private static List<ColoredMesh> OnTheFloor(List<ColoredMesh> parts)
        {
            V3 min = parts[0].Mesh.Min, max = parts[0].Mesh.Max;
            foreach (ColoredMesh part in parts)
            {
                V3 a = part.Mesh.Min, b = part.Mesh.Max;
                min = new V3(Math.Min(min.X, a.X), Math.Min(min.Y, a.Y), Math.Min(min.Z, a.Z));
                max = new V3(Math.Max(max.X, b.X), Math.Max(max.Y, b.Y), Math.Max(max.Z, b.Z));
            }
            var shift = new V3(-(min.X + max.X) / 2f, -min.Y, -(min.Z + max.Z) / 2f);
            var moved = new List<ColoredMesh>();
            foreach (ColoredMesh part in parts)
                moved.Add(new ColoredMesh(part.Mesh.Transformed(One, 0f, 0f, shift), part.Color, part.Surface));
            return moved;
        }
    }
}
