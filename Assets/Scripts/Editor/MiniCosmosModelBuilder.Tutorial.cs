using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        const string LanternSet = "lanterns";
        const string RiverSet = "riverpost";
        const string Jade = "Starter Jade", Rust = "Starter Rust", Pearl = "Starter Pearl";
        const string Copper = "Starter Copper", Honey = "Starter Honey", Ocean = "Starter Ocean";
        const string Moss = "Starter Moss";
        const string Wood = "Starter Maple", Coal = "Starter Coal", Amber = "Starter Glow", BlueGlass = "Starter Glass";
        const string WireInsulator = "Starter Wire Insulator";

        [MenuItem("Collectorria/Generate tutorial toys")]
        public static void BuildTutorialModels()
        {
            var maker = new MiniCosmosModelBuilder();
            EnsurePreviewRenderer();
            EnsureFolder(Models);
            EnsureFolder(Data + "/Materials");
            EnsureFolder(Data + "/Meshes");
            EnsureFolder(Data + "/Textures");
            maker._sphere = Primitive(PrimitiveType.Sphere);
            maker._cylinder = Primitive(PrimitiveType.Cylinder);
            maker.DefineStarterPalette();
            maker.BuildStarterSet(LanternSet, new Action<Transform, Transform, Transform>[] { maker.LanternToy, maker.WireBug, maker.SparkTrolley });
            maker.BuildStarterSet(RiverSet, new Action<Transform, Transform, Transform>[] { maker.Sluice, maker.Mailboat, maker.Mill, maker.BeaconToy, maker.PostCrab });
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Saved eight tutorial models with Base, PartA and PartB.");
        }

        [MenuItem("Collectorria/Generate wire beetle")]
        public static void BuildWireBug()
        {
            var maker = new MiniCosmosModelBuilder();
            maker._sphere = Primitive(PrimitiveType.Sphere);
            maker._cylinder = Primitive(PrimitiveType.Cylinder);
            maker.DefineStarterPalette();
            maker.BuildStarterSet(LanternSet, new Action<Transform, Transform, Transform>[] { maker.WireBug }, 2);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        // Portraits use the same renderer and lighting as the in-game model viewer.
        public static void ExportTutorialPortraits()
        {
            var type = Type.GetType("Faunaria.UI.ToyPreviewStage, Assembly-CSharp", true);
            MethodInfo render = type.GetMethod("Render");
            string destination = Environment.GetCommandLineArgs().SkipWhile(arg => arg != "-starterPortraitPath").Skip(1).First();
            Directory.CreateDirectory(destination);
            foreach (var series in Faunaria.Core.EggAlbum.TutorialSeries)
            foreach (int id in series.Toys)
            {
                string key = Faunaria.Core.EggAlbum.Toys[id].ModelKey;
                using var stage = (IDisposable)Activator.CreateInstance(type, true);
                var view = render.Invoke(stage, new object[] { key, 22f, 18f, 1.16f }) as RenderTexture;
                if (view == null || !view.IsCreated()) throw new InvalidOperationException($"Portrait did not render for {key}.");
                var old = RenderTexture.active;
                RenderTexture.active = view;
                var portrait = new Texture2D(view.width, view.height, TextureFormat.RGBA32, false);
                portrait.ReadPixels(new Rect(0, 0, view.width, view.height), 0, 0);
                portrait.Apply();
                File.WriteAllBytes(Path.Combine(destination, key + ".png"), portrait.EncodeToPNG());
                RenderTexture.active = old;
                Object.DestroyImmediate(portrait);
            }
        }

        public static void ExportTutorialAssemblySprites() => ExportAssemblySprites(
            Faunaria.Core.EggAlbum.TutorialSeries.SelectMany(series => series.Toys).Select(id => Faunaria.Core.EggAlbum.Toys[id]));

        public static void ExportCatalogAssemblySprites() => ExportAssemblySprites(Faunaria.Core.EggAlbum.Toys.Where(HasCatalogModel));

        static void ExportAssemblySprites(System.Collections.Generic.IEnumerable<Faunaria.Core.AlbumToy> toys)
        {
            var stageType = Type.GetType("Faunaria.UI.ToyPreviewStage, Assembly-CSharp", true);
            MethodInfo render = stageType.GetMethod("RenderAssemblySprite");
            var arguments = Environment.GetCommandLineArgs();
            string destination = arguments.SkipWhile(arg => arg != "-assemblySpritePath").Skip(1).First();
            string only = arguments.SkipWhile(arg => arg != "-assemblySpriteKey").Skip(1).FirstOrDefault();
            Directory.CreateDirectory(destination);
            using var stage = (IDisposable)Activator.CreateInstance(stageType, true);
            int exported = 0;
            foreach (var item in toys)
            {
                string key = item.ModelKey;
                if (only != null && key != only) continue;
                int parts = Faunaria.Core.BespokeAssembly.For(key)?.Parts.Length + 1 ?? 3;
                for (int part = 0; part < parts; part++)
                {
                    var source = render.Invoke(stage, new object[] { key, part }) as RenderTexture;
                    if (source == null || !source.IsCreated()) throw new InvalidOperationException($"Cannot render assembly sprite {key}, part {part}.");
                    var previous = RenderTexture.active;
                    var sprite = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                    try
                    {
                        RenderTexture.active = source;
                        sprite.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
                        sprite.Apply();
                        File.WriteAllBytes(Path.Combine(destination, $"{key}-{part}.png"), sprite.EncodeToPNG());
                    }
                    finally
                    {
                        RenderTexture.active = previous;
                        Object.DestroyImmediate(sprite);
                    }
                }
                exported++;
            }
            Debug.Log($"COLLECTORRIA_ASSEMBLY_SPRITES {exported}");
        }

        void BuildStarterSet(string series, Action<Transform, Transform, Transform>[] designs, int firstSlot = 1)
        {
            for (int i = 0; i < designs.Length; i++)
            {
                string key = $"{series}-{i + firstSlot:D2}";
                if (Faunaria.Core.BespokeAssembly.For(key) != null) continue;
                _meshPath = Data + "/Meshes/" + key + ".asset";
                if (AssetDatabase.LoadMainAssetAtPath(_meshPath) == null)
                    AssetDatabase.CreateAsset(new Mesh { name = key }, _meshPath);
                _savedMeshes = AssetDatabase.LoadAllAssetsAtPath(_meshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
                _nextMesh = 0;
                var root = new GameObject(key);
                try
                {
                    designs[i](Node(root.transform, "Base"), Node(root.transform, "PartA"), Node(root.transform, "PartB"));
                    if (PrefabUtility.SaveAsPrefabAsset(root, $"{Models}/{key}.prefab") == null)
                        throw new InvalidOperationException($"Could not save {key}.");
                }
                finally { Object.DestroyImmediate(root); }
            }
        }

        void DefineStarterPalette()
        {
            var glaze = StarterGrain("Enamel", false);
            var grain = StarterGrain("Wood", true);
            Paint(Jade, "36877F", .25f, .68f);
            Paint(Rust, "BE4936", .20f, .60f);
            Paint(Pearl, "F1DDB0", .06f, .65f);
            Paint(Copper, "B86436", .67f, .52f);
            Paint(Honey, "D4A254", .63f, .55f);
            Paint(Ocean, "265578", .16f, .58f);
            Paint(Wood, "B4784D", .02f, .33f);
            Paint(Coal, "28373A", .13f, .48f);
            Paint(Moss, "697540", .02f, .30f);
            Paint(Amber, "FFCC73", .12f, .68f, .66f);
            Paint(BlueGlass, "47B9CF", .28f, .76f, .17f);
            Paint(WireInsulator, "62BDAA", .07f, .69f);
            foreach (string color in new[] { Jade, Rust, Pearl, Copper, Honey, Ocean, Coal })
                _palette[color].SetTexture("_BaseMap", glaze);
            _palette[Wood].SetTexture("_BaseMap", grain);
        }

        static Texture2D StarterGrain(string name, bool wood)
        {
            string path = $"{Data}/Textures/Starter{name}.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (saved != null) return saved;
            const int size = 192;
            var colors = new Color32[size * size];
            var rng = new System.Random(wood ? 1873 : 401);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float waves = Mathf.Sin(y * .44f + Mathf.Sin(x * .035f) * 1.3f);
                float marble = Mathf.PerlinNoise(x * .042f, y * .042f);
                float speckle = Mathf.PerlinNoise(x * .29f, y * .31f);
                float value = wood ? .81f + waves * .064f + marble * .075f
                    : .88f + (marble - .5f) * .23f + (speckle - .5f) * .11f;
                if (!wood && marble > .69f && speckle > .61f) value = .99f;
                byte v = (byte)Mathf.Clamp((value + (float)rng.NextDouble() * .032f) * 255, 0, 255);
                colors[y * size + x] = new Color32(v,v,v,255);
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(colors);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        Transform Casting(Transform root, string label, string material, Vector3 center, Vector3 size, float radius = .065f, Vector3 rotation = default)
        {
            var mesh = RoundedBox(size, radius);
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; i++)
            {
                var point = vertices[i];
                var n = normals[i];
                uv[i] = Mathf.Abs(n.y) > .52f ? new Vector2(point.x, point.z) :
                    Mathf.Abs(n.x) > .52f ? new Vector2(point.z, point.y) : new Vector2(point.x, point.y);
                uv[i] = uv[i] * 1.4f + Vector2.one * .5f;
            }
            mesh.uv = uv;
            return Form(root, label, KeepMesh(mesh), material, center, Vector3.one, rotation);
        }

        void Rivet(Transform root, float x, float y, float z, float radius = .055f)
        {
            Orb(root, "Domed brass rivet", Honey, V(x,y,z), V(radius,radius,.041f));
            Rod(root, "Screw slot", Coal, V(x-radius*.22f,y,z-.021f), V(x+radius*.22f,y,z-.021f), .008f);
        }

        void Spokes(Transform root, string label, Vector3 hub, float radius, float rim, string color, int count)
        {
            Ring(root, label + " ring", color, hub, radius, rim, V(90,0,0));
            for (int i = 0; i < count; i++)
            {
                float angle = i * 2 * Mathf.PI / count;
                Rod(root, label + " spoke", Honey, hub, hub + V(Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius,0), rim * 1.68f);
            }
            Drum(root, label + " hub", Copper, hub + V(0,0,-.016f), rim * 5f, .075f, V(90,0,0));
            Rivet(root, hub.x, hub.y, hub.z-.064f, rim * 2.2f);
        }

        void Wheels(Transform root, float x, float y, float halfWidth, float diameter)
        {
            Rod(root, "Axle", Coal, V(x,y,-halfWidth), V(x,y,halfWidth), .075f);
            foreach (int side in new[] { -1, 1 })
            {
                var at = V(x,y,side * halfWidth);
                Drum(root, "Rubber tread", Coal, at, diameter, .068f, V(90,0,0));
                Drum(root, "Enamel wheel", Rust, at + V(0,0,side * .043f), diameter * .76f, .027f, V(90,0,0));
                Spokes(root, "Wheel", at + V(0,0,side * .059f), diameter * .26f, .014f, Honey, 6);
            }
        }

        Transform Faceted(Transform root, string name, string material, int panels, Vector3 center,
            (float height, float radius)[] profile)
        {
            var vertices = new System.Collections.Generic.List<Vector3>();
            var triangles = new System.Collections.Generic.List<int>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var outlineNormals = new System.Collections.Generic.List<Vector4>();
            Vector4 OutlineNormal(float angle, int row)
            {
                if (profile[row].radius == 0) return new Vector4(0, row == 0 ? -1 : 1, 0, 2);
                var before = profile[Mathf.Max(0, row - 1)];
                var after = profile[Mathf.Min(row + 1, profile.Length - 1)];
                float rise = after.height - before.height;
                Vector3 normal = V(Mathf.Sin(angle) * rise, before.radius - after.radius, -Mathf.Cos(angle) * rise).normalized;
                return new Vector4(normal.x, normal.y, normal.z, 2);
            }
            for (int i = 0; i < panels; i++)
            {
                float start = (i - .5f) * 2 * Mathf.PI / panels;
                float end = start + 2 * Mathf.PI / panels;
                for (int row = 1; row < profile.Length; row++)
                {
                    var low = profile[row - 1];
                    var high = profile[row];
                    int offset = vertices.Count;
                    vertices.Add(V(Mathf.Sin(start) * low.radius, low.height, -Mathf.Cos(start) * low.radius));
                    vertices.Add(V(Mathf.Sin(end) * low.radius, low.height, -Mathf.Cos(end) * low.radius));
                    vertices.Add(V(Mathf.Sin(end) * high.radius, high.height, -Mathf.Cos(end) * high.radius));
                    vertices.Add(V(Mathf.Sin(start) * high.radius, high.height, -Mathf.Cos(start) * high.radius));
                    outlineNormals.Add(OutlineNormal(start, row - 1));
                    outlineNormals.Add(OutlineNormal(end, row - 1));
                    outlineNormals.Add(OutlineNormal(end, row));
                    outlineNormals.Add(OutlineNormal(start, row));
                    float u = (i % 4) * .25f, v = (row - 1f) / (profile.Length - 1);
                    float top = row / (profile.Length - 1f);
                    uvs.Add(new Vector2(u, v)); uvs.Add(new Vector2(u + .25f, v));
                    uvs.Add(new Vector2(u + .25f, top)); uvs.Add(new Vector2(u, top));
                    triangles.Add(offset); triangles.Add(offset + 2); triangles.Add(offset + 1);
                    triangles.Add(offset); triangles.Add(offset + 3); triangles.Add(offset + 2);
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, outlineNormals);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Form(root, name, KeepMesh(mesh), material, center, Vector3.one, default);
        }

        void Envelope(Transform root, Vector3 center, Vector3 rotation, float scale = 1)
        {
            var note = Node(root, "Folded post envelope", center);
            note.localEulerAngles = rotation;
            note.localScale = Vector3.one * scale;
            Casting(note,"Cream paper",Pearl,Vector3.zero,V(.29f,.196f,.022f),.012f);
            Rod(note,"Folded seam",Wood,V(-.138f,.086f,-.013f),V(0,-.02f,-.013f),.009f);
            Rod(note,"Folded seam",Wood,V(.138f,.086f,-.013f),V(0,-.02f,-.013f),.009f);
            Drum(note,"Red sealing wax",Rust,V(0,-.024f,-.021f),.058f,.016f,V(90,0,0));
            Ring(note,"Pressed seal",Copper,V(0,-.024f,-.032f),.018f,.005f,V(90,0,0));
        }

        void LanternToy(Transform b, Transform a, Transform cap)
        {
            Drum(b,"Rubber foot",Coal,V(0,-.54f,0),.72f,.10f);
            Drum(b,"Spun brass base",Copper,V(0,-.43f,0),.67f,.15f);
            Ring(b,"Foot bead",Honey,V(0,-.36f,0),.32f,.025f);
            Drum(b,"Turquoise body",Jade,V(0,-.31f,0),.56f,.21f);
            Ring(b,"Bulb seat",Honey,V(0,-.20f,0),.235f,.034f);
            for (int i = 0; i < 8; i++)
            {
                float az = i * Mathf.PI / 4;
                Orb(b,"Enamel fluting",Pearl,V(.278f*Mathf.Cos(az),-.295f,.278f*Mathf.Sin(az)),V(.031f,.097f,.031f));
            }
            Faceted(a,"Eight panes of amber glass",Amber,8,V(0,-.155f,0),
                new[]{(0f,0f),(.008f,.197f),(.075f,.213f),(.47f,.201f),(.546f,.175f),(.55f,0f)});
            for(int i=0;i<8;i++)
            {
                var field = Node(b,"Painted sprig");
                field.localEulerAngles = V(0,i*45f,0);
                Rod(field,"Gold painted stem",Honey,V(-.031f,-.38f,-.282f),V(.026f,-.238f,-.282f),.009f);
                Orb(field,"Painted leaf",Honey,V(-.026f,-.306f,-.284f),V(.033f,.066f,.013f),V(0,0,49));
                Orb(field,"Painted leaf",Honey,V(.026f,-.277f,-.285f),V(.028f,.055f,.013f),V(0,0,-44));
            }
            for (int i = 0; i < 8; i++)
            {
                float az = i * Mathf.PI / 4;
                Rod(a,"Lens cage",Honey,V(.213f*Mathf.Cos(az),-.16f,.213f*Mathf.Sin(az)),
                    V(.183f*Mathf.Cos(az),.39f,.183f*Mathf.Sin(az)),.024f);
            }
            Ring(a,"Top band",Copper,V(0,.39f,0),.193f,.024f);
            Faceted(cap,"Raised enamel roof",Jade,8,V(0,.42f,0),new[] { (0f,.23f),(.033f,.253f),(.078f,.192f),(.131f,.112f),(.144f,0f) });
            Ring(cap,"Rolled brim",Honey,V(0,.444f,0),.249f,.022f);
            Ring(cap,"Carrying loop",Honey,V(0,.675f,0),.124f,.024f,V(90,0,0));
            Orb(cap,"Handle hinge",Copper,V(0,.556f,0),V(.118f,.09f,.118f));
        }

        void WireBug(Transform body, Transform spool, Transform key)
        {
            Casting(body,"Red enamel chassis",Rust,V(0,-.105f,0),V(.74f,.30f,.49f),.14f);
            Casting(body,"Bronze undercarriage",Coal,V(.015f,-.224f,0),V(.66f,.113f,.44f),.044f);
            Orb(body,"Jade enamel head",Jade,V(-.397f,-.066f,0),V(.30f,.315f,.367f));
            Ring(body,"Rolled face surround",Honey,V(-.472f,-.068f,0),.142f,.018f,V(0,0,90));
            Orb(body,"Jade face plate",Jade,V(-.503f,-.064f,0),V(.106f,.261f,.272f));
            for (int side=-1;side<=1;side+=2)
            {
                Orb(body,"Porcelain eye",Pearl,V(-.537f,-.012f,side*.060f),V(.042f,.095f,.082f));
                Orb(body,"Glass pupil",Coal,V(-.558f,-.016f,side*.057f),V(.025f,.057f,.045f));
                Orb(body,"Eye glint",Pearl,V(-.571f,-.004f,side*.056f),V(.01f,.018f,.016f));
                Orb(body,"Enamel cheek",Copper,V(-.543f,-.071f,side*.105f),V(.022f,.036f,.044f));
                Rod(body,"Curved antenna stem",Honey,V(-.432f,.048f,side*.103f),V(-.482f,.163f,side*.138f),.024f);
                Rod(body,"Antenna tip",Copper,V(-.482f,.163f,side*.138f),V(-.555f,.243f,side*.179f),.02f);
                Orb(body,"Amber antenna bead",Amber,V(-.557f,.244f,side*.179f),V(.058f,.058f,.058f));

                Orb(body,"Rounded red wing",Rust,V(.035f,-.078f,side*.180f),V(.619f,.227f,.240f),V(side*13,0,7));
                Rod(body,"Rolled wing hem",Copper,V(-.188f,-.162f,side*.239f),V(.225f,-.131f,side*.255f),.020f);
                for (int i=0;i<4;i++)
                {
                    var at=V(-.16f+i*.11f,-.127f,side*.28f);
                    Orb(body,"Wing rivet",Honey,at,V(.034f,.034f,.023f));
                }
                for (int leg=-1;leg<=1;leg++)
                {
                    var hip=V(leg*.184f,-.145f,side*.204f);
                    var knee=V(leg*.224f,-.194f,side*.307f);
                    var foot=V(leg*.258f-.009f,-.295f,side*.368f);
                    var linkage=Node(body,"Leg linkage",hip);
                    Orb(linkage,"Pressed hip bearing",Copper,Vector3.zero,V(.091f,.09f,.082f));
                    Rod(linkage,"Upper brass leg",Honey,Vector3.zero,knee-hip,.048f);
                    Rod(linkage,"Lower brass leg",Copper,knee-hip,foot-hip,.04f);
                    Orb(linkage,"Knee pin",Honey,knee-hip,V(.074f,.074f,.074f));
                    Orb(linkage,"Copper boot",Honey,foot-hip,V(.095f,.052f,.073f));
                    Rod(linkage,"Brass toe",Pearl,foot-hip+V(-.041f,-.013f,-.023f),foot-hip+V(-.049f,-.013f,.023f),.011f);
                }
            }
            Rod(body,"Smile left",Coal,V(-.555f,-.093f,-.041f),V(-.563f,-.116f,0),.018f);
            Rod(body,"Smile right",Coal,V(-.563f,-.116f,0),V(-.555f,-.093f,.041f),.018f);

            Casting(body,"Coil saddle",Jade,V(0,.021f,0),V(.457f,.094f,.310f),.038f);
            Ring(body,"Coil mounting collar",Honey,V(0,.070f,0),.126f,.019f);
            Drum(body,"Recessed spindle socket",Coal,V(0,.055f,0),.188f,.024f);
            foreach (int side in new[] {-1,1})
            {
                Casting(body,"Spindle bearing mount",Copper,V(side*.225f,.107f,0),V(.067f,.182f,.144f),.028f);
                Orb(body,"Bearing cap",Honey,V(side*.225f,.176f,0),V(.092f,.089f,.100f));
            }

            Drum(body,"Winder housing",Copper,V(.357f,-.070f,.028f),.179f,.059f,V(0,0,90));
            Ring(body,"Winder collar",Honey,V(.389f,-.070f,.028f),.075f,.018f,V(0,0,90));
            Drum(body,"Winder bore",Coal,V(.398f,-.070f,.028f),.108f,.013f,V(0,0,90));
            for(int tooth=0;tooth<10;tooth++)
            {
                float angle=tooth*Mathf.PI/5;
                Orb(body,"Winder collar studs",Honey,V(.381f,-.07f+Mathf.Sin(angle)*.081f,.028f+Mathf.Cos(angle)*.081f),V(.025f,.026f,.026f));
            }

            Drum(spool,"Coil carrier",Jade,V(0,.10f,0),.149f,.075f);
            var winding=Node(spool,"Winding drum",V(0,.255f,0));
            Drum(winding,"Copper barrel core",Coal,Vector3.zero,.33f,.403f,V(0,0,90));
            for(int i=-9;i<=9;i++)
                Ring(winding,"Copper winding",i%5==0 ? Honey : Copper,V(i*.0214f,0,0),.166f,.012f,V(0,0,90));
            foreach(int side in new[] {-1,1})
            {
                Drum(winding,"Spool flange",Jade,V(side*.219f,0,0),.407f,.046f,V(0,0,90));
                Ring(winding,"Rolled spool rim",Honey,V(side*.246f,0,0),.192f,.015f,V(0,0,90));
                Drum(winding,"Spool hub",Copper,V(side*.251f,0,0),.137f,.037f,V(0,0,90));
                for(int n=0;n<8;n++)
                {
                    float angle=n*Mathf.PI/4;
                    Orb(winding,"Flange lacing rivet",Honey,V(side*.247f,Mathf.Cos(angle)*.139f,Mathf.Sin(angle)*.139f),V(.026f,.031f,.031f));
                }
            }

            Node(spool,"Wire outlet",V(-.077f,.207f,-.175f));
            var terminal=Node(body,"Wire terminal",V(-.335f,-.072f,-.246f));
            Drum(terminal,"Terminal frame",Copper,Vector3.zero,.162f,.039f,V(90,0,0));
            Drum(terminal,"Terminal recess",Coal,V(0,0,-.025f),.103f,.013f,V(90,0,0));
            Ring(terminal,"Ceramic socket liner",WireInsulator,V(0,0,-.034f),.050f,.022f,V(90,0,0));
            Ring(terminal,"Terminal brass bevel",Honey,V(0,0,-.018f),.075f,.009f,V(90,0,0));
            Rod(body,"Saddle wire guide",Honey,V(-.145f,.045f,-.233f),V(-.171f,.056f,-.288f),.029f);
            var lead=Node(body,"Installed lead");
            Vector3[] route={V(-.077f,.207f,-.175f),V(-.119f,.127f,-.236f),V(-.162f,.056f,-.273f),
                V(-.209f,-.008f,-.287f),V(-.273f,-.059f,-.286f),V(-.335f,-.072f,-.279f)};
            for(int i=1;i<route.Length;i++)
            {
                Rod(lead,"Copper lead",Copper,route[i-1],route[i],.025f);
                Orb(lead,"Rounded lead bend",Copper,route[i],V(.025f,.025f,.025f));
            }
            Drum(lead,"Plug ferrule",Honey,V(-.335f,-.072f,-.279f),.058f,.039f,V(90,0,0));
            Drum(lead,"Plug ceramic sleeve",WireInsulator,V(-.335f,-.072f,-.300f),.065f,.018f,V(90,0,0));

            Casting(key,"Square spindle",Honey,V(.433f,-.07f,.028f),V(.163f,.075f,.075f),.014f);
            Rod(key,"Winder shaft",Copper,V(.477f,-.070f,.028f),V(.623f,-.070f,.028f),.083f);
            Drum(key,"Key shoulder",Honey,V(.500f,-.07f,.028f),.118f,.038f,V(0,0,90));
            foreach (int side in new[] {-1,1})
                Ring(key,"Cast key bow",Honey,V(.623f,-.070f+side*.083f,.028f),.074f,.023f,V(0,0,90));
            Orb(key,"Key center rivet",Copper,V(.629f,-.070f,.028f),V(.060f,.104f,.087f));
            Node(key,"Winding grip",V(.625f,.059f,.028f));
        }

        void SparkTrolley(Transform b, Transform box, Transform axle)
        {
            Casting(b,"Painted chassis",Jade,V(0,-.069f,0),V(1.12f,.18f,.61f));
            for(int plank=0;plank<7;plank++)
                Casting(b,"Maple deck plank",Wood,V(-.424f+plank*.142f,.036f,0),V(.137f,.076f,.56f),.018f);
            Rod(b,"Hitch",Honey,V(-.392f,-.084f,-.28f),V(-.659f,-.085f,-.31f),.045f);
            Ring(b,"Front coupling",Honey,V(-.637f,-.089f,-.324f),.060f,.015f,V(90,0,0));
            Casting(b,"Front bumper",Copper,V(-.565f,-.074f,0),V(.09f,.105f,.68f));
            Casting(b,"Rear buffer",Copper,V(.551f,-.075f,0),V(.085f,.105f,.67f));
            for(int i=-2;i<=2;i++)
                Rivet(b,i*.18f,-.056f,-.309f,.042f);
            Wheels(axle,-.34f,-.22f,.295f,.255f);
            Wheels(axle,.34f,-.22f,.295f,.255f);
            Casting(box,"Crate ends",Wood,V(.05f,.218f,0),V(.69f,.31f,.45f),.045f);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<3;i++) Casting(box,"Crate plank",Pearl,V(.05f,.11f+i*.09f,side*.237f),V(.64f,.062f,.024f));
                Rod(box,"Corner brass brace",Honey,V(side*.28f,.07f,-.247f),V(side*.28f,.352f,-.247f),.027f);
            }
            Casting(box,"Leather retaining strap",Wood,V(-.08f,.219f,-.261f),V(.091f,.31f,.026f),.013f);
            Casting(box,"Strap clasp",Honey,V(-.08f,.224f,-.284f),V(.106f,.076f,.021f),.010f);
            Casting(box,"Clasp recess",Coal,V(-.08f,.224f,-.296f),V(.065f,.036f,.008f),.005f);
            for(int col=-1;col<=1;col+=2)
            for(int row=0;row<3;row++)
                Rivet(box,col*.297f,.13f+row*.092f,-.255f,.039f);
            Orb(box,"Packed amber bulb",Amber,V(.08f,.414f,0),V(.28f,.24f,.25f));
        }

        void Sluice(Transform b, Transform gate, Transform wheel)
        {
            Casting(b,"Stone sluice plinth",Pearl,V(0,-.369f,0),V(1.15f,.18f,.56f));
            for(int span=-1;span<=1;span+=2)
            {
                Casting(b,"Post",Jade,V(span*.426f,.055f,0),V(.19f,.74f,.34f),.045f);
                Casting(b,"Post cap",Honey,V(span*.426f,.425f,0),V(.244f,.062f,.36f));
                Faceted(b,"Hammered brass finial",Honey,10,V(span*.426f,.426f,0),new[]{(0f,.134f),(.038f,.121f),(.095f,.077f),(.121f,.025f),(.122f,0f)});
                Orb(b,"Post finial knob",Copper,V(span*.426f,.558f,0),V(.062f,.055f,.062f));
                Rivet(b,span*.424f,.278f,-.176f);
                Rivet(b,span*.424f,-.196f,-.176f);
            }
            Casting(b,"Crossbeam",Jade,V(0,.257f,.005f),V(.89f,.13f,.25f));
            for(int i=-2;i<=2;i++) Casting(gate,"Gate slat",Wood,V(i*.135f,-.115f,-.034f),V(.126f,.45f,.14f),.024f);
            Casting(gate,"Gate lower strap",Honey,V(0,-.279f,-.118f),V(.65f,.061f,.028f));
            Casting(gate,"Gate upper strap",Copper,V(0,.04f,-.118f),V(.65f,.061f,.028f));
            for(int slat=-2;slat<=2;slat++)
            {
                Rivet(gate,slat*.135f,.039f,-.14f,.039f);
                Orb(gate,"Moss along slat",Moss,V(slat*.135f+.031f,-.323f,-.113f),V(.059f,.108f,.034f),V(0,0,slat*5));
            }
            Rod(gate,"Lift chain left",Honey,V(-.236f,.08f,-.111f),V(0,.248f,-.066f),.018f);
            Rod(gate,"Lift chain right",Honey,V(.236f,.08f,-.111f),V(0,.248f,-.066f),.018f);
            Rod(wheel,"Lift axle",Coal,V(.45f,.19f,.014f),V(.645f,.19f,.014f),.068f);
            var face=Node(wheel,"Winch face",V(.635f,.19f,.014f));
            face.localEulerAngles=V(0,90,0);
            Spokes(face,"Winch",Vector3.zero,.23f,.027f,Rust,5);
        }

        void Mailboat(Transform b, Transform a, Transform r)
        {
            Vector2[] side={new(-.68f,.03f),new(-.49f,-.28f),new(.42f,-.29f),new(.65f,-.116f),new(.66f,.03f)};
            PlateShape(b,"Cast boat hull",Rust,Vector3.zero,side,.64f);
            Casting(b,"Cream gunwale",Pearl,V(-.012f,.035f,0),V(1.18f,.064f,.64f),.027f);
            Casting(b,"Maple deck",Wood,V(-.02f,.067f,0),V(.97f,.042f,.48f),.018f);
            for(int i=-2;i<=2;i++) Rivet(b,i*.19f,-.092f,-.327f,.05f);
            Casting(a,"Pilothouse",Ocean,V(-.123f,.229f,0),V(.43f,.32f,.39f));
            Casting(a,"Wheelhouse roof",Pearl,V(-.12f,.411f,0),V(.51f,.084f,.44f));
            for(int i=-1;i<=1;i++) Casting(a,"Port window",BlueGlass,V(-.125f+i*.127f,.268f,-.198f),V(.087f,.11f,.028f),.025f);
            Drum(a,"Funnel",Copper,V(.043f,.48f,.09f),.11f,.137f);
            Drum(a,"Funnel rim",Honey,V(.043f,.555f,.09f),.145f,.036f);
            Casting(b,"Mail sack",Wood,V(.276f,.156f,.05f),V(.23f,.166f,.24f));
            Envelope(b,V(.17f,.105f,-.358f),V(0,4,-8),1.02f);
            for(int sideIndex=-1;sideIndex<=1;sideIndex+=2)
            {
                float z=sideIndex*.255f;
                for(int k=-2;k<=2;k++)
                    Rod(b,"Rail stanchion",Honey,V(k*.201f,.072f,z),V(k*.201f,.187f,z),.024f);
                Rod(b,"Fore rail",Honey,V(-.49f,.186f,z),V(-.18f,.186f,z),.021f);
                Rod(b,"After rail",Honey,V(.26f,.186f,z),V(.514f,.186f,z),.021f);
            }
            Rod(a,"Stern roof trim",Honey,V(-.359f,.435f,-.21f),V(.113f,.435f,-.21f),.017f);
            Rod(r,"Rudder shaft",Honey,V(.54f,-.047f,0),V(.745f,-.047f,0),.067f);
            Casting(r,"Rudder blade",Jade,V(.719f,-.17f,0),V(.19f,.27f,.093f),.034f);
            Ring(r,"Rudder grip",Honey,V(.733f,.05f,0),.078f,.020f,V(90,0,0));
        }

        void Mill(Transform b, Transform a, Transform cap)
        {
            Lathe(b,"Stucco tapered tower",Pearl,V(0,-.496f,0),new[]{(0f,.32f),(.09f,.35f),(.28f,.31f),(.865f,.229f),(1.04f,.23f)});
            Ring(b,"Masonry base trim",Copper,V(0,-.397f,0),.34f,.025f);
            Ring(b,"Top stone cornice",Honey,V(0,.545f,0),.237f,.022f);
            Casting(b,"Painted hatch",Ocean,V(0,-.257f,-.285f),V(.174f,.23f,.034f),.042f);
            Rivet(b,.052f,-.267f,-.313f,.045f);
            for(int i=0;i<10;i++)
            {
                float theta=i*36;
                Quaternion turn=Quaternion.Euler(0,theta,0);
                Casting(b,"Set masonry block",Pearl,turn*V(0,-.374f,-.309f),V(.16f,.094f,.068f),.022f,V(0,theta,0));
            }
            Rod(b,"Brass outlet",Copper,V(.08f,-.312f,-.275f),V(.45f,-.312f,-.275f),.089f);
            Orb(b,"Outlet elbow",Copper,V(.445f,-.317f,-.275f),V(.102f,.103f,.102f));
            Drum(b,"Outlet flange",Honey,V(.445f,-.374f,-.275f),.121f,.035f);
            for(int i=0;i<4;i++)
            {
                float angle=i*90;
                Quaternion yaw=Quaternion.Euler(0,angle,0);
                Casting(b,"Inset leaded window",BlueGlass,yaw*V(0,.078f,-.281f),V(.102f,.141f,.028f),.026f,V(0,angle,0));
                Rod(b,"Window mullion",Honey,yaw*V(0,.014f,-.301f),yaw*V(0,.136f,-.301f),.012f);
            }
            Lathe(cap,"Copper mill roof",Jade,V(0,.552f,0),new[]{(0f,.27f),(.08f,.253f),(.206f,.16f),(.287f,.055f),(.307f,0f)});
            Ring(cap,"Roof lip",Honey,V(0,.561f,0),.262f,.023f);
            Orb(cap,"Roof finial",Honey,V(0,.868f,0),V(.078f,.086f,.078f));
            var rotor=Node(a,"Sail spider",V(0,.325f,-.328f));
            for(int i=0;i<4;i++)
            {
                var arm=Node(rotor,"Individual sail");
                arm.localEulerAngles=V(0,0,i*90+29);
                Casting(arm,"Sail spar",Honey,V(0,.28f,0),V(.038f,.52f,.035f));
                Casting(arm,"Painted sailcloth",Pearl,V(.082f,.354f,0),V(.158f,.295f,.044f),.026f);
                for(int rib=0;rib<4;rib++)
                    Rod(arm,"Sail cross stitch",Copper,V(.008f,.239f+rib*.068f,-.025f),V(.151f,.239f+rib*.068f,-.025f),.009f);
            }
            Drum(a,"Sail axle rose",Rust,V(0,.325f,-.381f),.179f,.068f,V(90,0,0));
            Rivet(a,0,.325f,-.437f,.081f);
        }

        void BeaconToy(Transform b, Transform a, Transform cap)
        {
            Drum(b,"Foundation",Coal,V(0,-.54f,0),.73f,.13f);
            Lathe(b,"Porcelain tower",Pearl,V(0,-.493f,0),new[]{(0f,.31f),(.145f,.29f),(.59f,.215f),(.684f,.21f)});
            Lathe(b,"Lower scarlet stripe",Rust,V(0,-.411f,0),new[]{(0f,.302f),(.119f,.283f)});
            Lathe(b,"Upper scarlet stripe",Rust,V(0,-.117f,0),new[]{(0f,.259f),(.142f,.235f)});
            Casting(b,"Door frame",Ocean,V(0,-.356f,-.287f),V(.151f,.197f,.032f),.028f);
            Rivet(b,.045f,-.363f,-.31f,.036f);
            Drum(b,"Lens platform",Honey,V(0,.231f,0),.489f,.057f);
            Faceted(a,"Cut turquoise prism",BlueGlass,10,V(0,.265f,0),
                new[]{(0f,0f),(.049f,.106f),(.115f,.155f),(.215f,.155f),(.277f,.097f),(.312f,0f)});
            Ring(b,"Balcony rail",Honey,V(0,.313f,0),.275f,.017f);
            Ring(b,"Balcony rim",Copper,V(0,.223f,0),.271f,.024f);
            for(int i=0;i<8;i++)
            {
                float t=i*Mathf.PI*.25f;
                var peg=V(Mathf.Sin(t)*.266f,.226f,Mathf.Cos(t)*.266f);
                Rod(b,"Balcony picket",Honey,peg,peg+V(0,.086f,0),.016f);
            }
            for(int i=0;i<10;i++)
            {
                float angle=i*Mathf.PI/5;
                Rod(a,"Window frame",Honey,V(.18f*Mathf.Cos(angle),.275f,.18f*Mathf.Sin(angle)),
                    V(.18f*Mathf.Cos(angle),.575f,.18f*Mathf.Sin(angle)),.021f);
            }
            Ring(a,"Fresnel trim",Honey,V(0,.42f,0),.182f,.011f);
            Ring(a,"Upper glass band",Honey,V(0,.587f,0),.19f,.019f);
            Lathe(cap,"Scarlet roof",Rust,V(0,.59f,0),new[]{(0f,.251f),(.057f,.24f),(.154f,.12f),(.181f,.066f),(.193f,0f)});
            Ring(cap,"Drip edge",Honey,V(0,.599f,0),.249f,.020f);
            Orb(cap,"Finial",Honey,V(0,.787f,0),V(.076f,.097f,.076f));
        }

        void PostCrab(Transform b, Transform a, Transform bag)
        {
            Orb(b,"Enamel crab shell",Rust,V(0,-.029f,0),V(.64f,.39f,.52f));
            Orb(b,"Pearl belly",Pearl,V(0,-.143f,0),V(.57f,.21f,.45f));
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<3;i++)
                {
                    float z=-.146f+i*.136f;
                    Vector3 knee=V(side*(.362f+i*.013f),-.17f,z+.01f);
                    Rod(b,"First leg joint",Copper,V(side*.244f,-.097f,z),knee,.056f);
                    Rod(b,"Articulated foot",Rust,knee,V(side*(.416f+i*.019f),-.277f,z+.042f),.053f);
                    Orb(b,"Knee rivet",Honey,knee,V(.082f,.082f,.082f));
                }
                Rod(b,"Eye stalk",Honey,V(side*.115f,.079f,-.219f),V(side*.136f,.225f,-.215f),.052f);
                Orb(b,"Cream eye",Pearl,V(side*.14f,.233f,-.238f),V(.128f,.132f,.103f));
                Orb(b,"Pupil",Coal,V(side*.14f,.237f,-.287f),V(.062f,.077f,.037f));
                Rod(a,"Claw arm",Copper,V(side*.161f,-.073f,-.247f),V(side*.386f,.05f,-.386f),.079f);
                Orb(a,"Large pincer",Rust,V(side*.415f,.077f,-.4f),V(.228f,.142f,.19f),V(0,0,side*23));
                Orb(a,"Small pincer",Honey,V(side*.454f,.014f,-.437f),V(.145f,.094f,.132f),V(0,0,-side*18));
            }
            Casting(b,"Chest plaque",Pearl,V(0,.066f,-.248f),V(.178f,.108f,.029f),.028f);
            Casting(bag,"Leather post bag",Wood,V(0,.236f,.083f),V(.37f,.232f,.283f),.048f);
            Casting(bag,"Bag flap",Copper,V(0,.269f,-.066f),V(.371f,.116f,.03f),.027f);
            Casting(bag,"Buckle",Honey,V(0,.221f,-.091f),V(.087f,.079f,.024f),.016f);
            for(int i=-3;i<=3;i++)
                Rod(bag,"Stitched bag seam",Pearl,V(i*.042f-.013f,.302f,-.086f),V(i*.042f+.012f,.302f,-.086f),.009f);
            for(int i=-2;i<=2;i++)
                Rivet(b,i*.085f,.102f,-.259f,.028f);
            Envelope(a,V(0,-.047f,-.408f),V(-9,3,12),.96f);
        }
    }
}
