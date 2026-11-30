using System;
using System.Collections.Generic;
using System.Linq;
using Faunaria.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        readonly struct CatalogPalette
        {
            public readonly string Main, Dark, Trim;
            public CatalogPalette(string main, string dark, string trim) { Main = main; Dark = dark; Trim = trim; }
        }

        static CatalogPalette ThemeFor(string key) => key.Split('-')[0] switch
        {
            "bakery" => new("Fawn", "Tan", "Red"),
            "deep" => new("Blue", "Navy", "Gold"),
            "garden" => new("Leaf", "Deep teal", "Rose"),
            "reef" => new("Teal", "Glass", "Rose"),
            "summit" => new("Ivory blue", "Panel blue", "Red"),
            "clock" => new("Brass", "Copper", "Teal"),
            "cloud" => new("Ivory blue", "Blue", "Gold"),
            "dino" => new("Moss green", "Leaf", "Fawn"),
            "aurora" => new("Lavender", "Night violet", "Cyan"),
            _ => new("Rose", "Wine", "Gold")
        };

        static bool HasCatalogModel(AlbumToy toy) => !toy.IsTutorialToy && !toy.ModelKey.StartsWith("mini-", StringComparison.Ordinal)
            && BespokeAssembly.For(toy.ModelKey) == null;

        [MenuItem("Collectorria/Generate collection assembly models")]
        public static void BuildAssemblyCatalog()
        {
            EnsurePreviewRenderer();
            EnsureFolder(Models);
            EnsureFolder(Data + "/Meshes");
            EnsureFolder(Data + "/Materials");
            var maker = new MiniCosmosModelBuilder
            {
                _sphere = Primitive(PrimitiveType.Sphere),
                _cylinder = Primitive(PrimitiveType.Cylinder)
            };
            maker.DefinePalette();
            maker.Paint("Moss green", "829555", .03f, .32f);
            maker.Paint("Leaf", "588D53", .04f, .47f);
            maker.Paint("Rose", "D96075", .06f, .57f);
            maker.Paint("Ivory blue", "AECBD4", .18f, .53f);

            int count = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var toy in EggAlbum.Toys.Where(HasCatalogModel))
                {
                    if (!ToyMechanisms.TryGet(toy.ModelKey, out var spec)) throw new InvalidOperationException(toy.ModelKey);
                    maker.BuildCatalogModel(spec);
                    count++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"COLLECTORRIA_CATALOG_MODELS {count}");
        }

        public static void BuildAndExportAssemblyCatalog()
        {
            BuildAssemblyCatalog();
            ExportCatalogAssemblySprites();
        }

        void BuildCatalogModel(ToyMechanism spec)
        {
            _meshPath = $"{Data}/Meshes/{spec.Key}.asset";
            if (AssetDatabase.LoadMainAssetAtPath(_meshPath) == null)
                AssetDatabase.CreateAsset(new Mesh { name = spec.Key }, _meshPath);
            _savedMeshes = AssetDatabase.LoadAllAssetsAtPath(_meshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
            _nextMesh = 0;
            var palette = ThemeFor(spec.Key);
            var root = new GameObject(spec.Key);
            try
            {
                Transform body = Node(root.transform, "Base");
                BuildCatalogBody(body, spec, palette);
                for (int part = 1; part <= 2; part++)
                {
                    string shape = part == 1 ? spec.ShapeA : spec.ShapeB;
                    var (position, outward) = CatalogMount(spec, part);
                    var node = Node(root.transform, part == 1 ? "PartA" : "PartB", position);
                    var marker = Node(root.transform, part == 1 ? "Assembly socket A" : "Assembly socket B", position);
                    Vector3 up = Mathf.Abs(outward.y) > .9f ? Vector3.forward : Vector3.up;
                    marker.localRotation = Quaternion.LookRotation(outward, up);
                    marker.localScale = new Vector3(part == 1 ? .17f : .192f, part == 1 ? 0 : 1, 1);
                    bool round = part == 2;
                    string metal = round ? "Gold" : "Chrome";
                    Rod(body, spec.PartName(part) + " · посадочное место", palette.Dark, position - outward * .12f, position - outward * .016f, .22f);
                    Ring(body, "Inset ferrule", metal, position - outward * .018f, .105f, .021f,
                        Quaternion.FromToRotation(Vector3.up, outward).eulerAngles);
                    var grip = Node(node, spec.PartName(part), outward * .044f);
                    BuildCatalogPart(grip, spec, shape, palette, outward, part);
                    Rod(node, "Matching collar", metal, outward * .012f, outward * .081f, .148f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, $"{Models}/{spec.Key}.prefab", out bool saved);
                if (!saved) throw new InvalidOperationException(spec.Key);
            }
            finally { Object.DestroyImmediate(root); }
        }

        static bool CreatureShape(string shape) => shape is
            "Badger" or "Bee" or "Bird" or "Crab" or "Deer" or "Fox" or "Goat" or "Hedgehog" or "Jelly" or
            "Ladybug" or "Longneck" or "Mouse" or "Octopus" or "Owl" or "Penguin" or "Pterosaur" or "Puppy" or
            "Rabbit" or "Raccoon" or "Raptor" or "Ray" or "Seahorse" or "Snail" or "Squirrel" or
            "Stegosaur" or "Triceratops" or "Turtle" or "Walrus";

        static (Vector3, Vector3) CatalogMount(ToyMechanism spec, int part)
        {
            string shape = part == 1 ? spec.ShapeA : spec.ShapeB;
            bool repeat = spec.ShapeA == spec.ShapeB;
            float side = part == 1 ? -1 : 1;
            if (repeat) return (V(side * .32f, .15f, -.055f), Vector3.right * side);
            if (shape == "Head") return (V(0, .22f, -.23f), V(0, .65f, -.76f));
            if (shape is "Axle" or "Roller")
                return (V(side * .34f, -.20f, .02f), Vector3.right * side);
            if (shape == "Wheel")
            {
                if (spec.Key == "festival-04") return (V(-.31f, .15f, .045f), Vector3.left);
                if (spec.BodyShape == "Carousel") return (V(0, -.22f, -.025f), Vector3.up);
                return (V(side * .34f, -.06f, .03f), Vector3.right * side);
            }
            if (shape == "Sails" && spec.BodyShape == "Aircraft")
                return (V(0, .21f, .075f), Vector3.up);
            if (shape == "Cabin" && spec.Key == "festival-04")
                return (V(-.26f, -.18f, .18f), Vector3.left);
            if (shape is "Tail" or "Rudder")
            {
                float rear = spec.BodyShape is "Boat" or "Aircraft" or "Airship" ? .46f : .33f;
                return (V(0, .05f, rear), Vector3.forward);
            }
            if (shape is "Nozzle" or "Hook" or "Propeller" or "Needle" or "Claws")
                return (V(side * .15f, -.025f, -.34f), Vector3.back);
            if (shape == "Door") return (V(-.16f, .02f, -.337f), Vector3.back);
            if (shape is "Lens" or "Glass") return (V(side * .15f, .19f, -.34f), Vector3.back);
            if (shape is "Sails" && spec.BodyShape == "Tower")
                return (V(0, .39f, -.21f), Vector3.back);
            if (shape is "Wing" or "Flippers" or "Horns" or "Panel" or "Crank" or "Fin")
                return (V(side * .32f, .15f, -.01f), Vector3.right * side);
            if (shape is "Roof" or "Mushroom" or "Cone" or "Dome" or "Tower" or "Ears" or "Bell" or "Plates" or "Shell")
            {
                float top = spec.BodyShape is "Tower" or "Rocket" or "Castle" ? .53f : spec.BodyShape is "House" or "Cabin" ? .40f : .31f;
                return (V(side * .08f, top, shape == "Ears" ? -.27f : .055f), Vector3.up);
            }
            if (CreatureShape(spec.BodyShape))
                return (V(side * .31f, .035f, -.24f), V(side * .6f, .2f, -.77f));
            float height = spec.BodyShape is "Tower" or "Rocket" ? .46f : spec.BodyShape is "House" or "Cabin" or "Instrument" ? .32f : .23f;
            return (V(side * .225f, height, part == 1 ? -.09f : .15f), V(side * .36f, .92f, -.16f));
        }

        void BuildCatalogBody(Transform body, ToyMechanism spec, CatalogPalette p)
        {
            if (CreatureShape(spec.BodyShape)) { CatalogCreature(body, spec, p); return; }
            switch (spec.BodyShape)
            {
                case "Rocket":
                case "Tower":
                case "Bell":
                case "Volcano":
                    CatalogTower(body, spec, p);
                    break;
                case "Boat":
                case "Rover":
                case "Cart":
                case "Engine":
                case "Bike":
                case "Aircraft":
                case "Airship":
                case "Saucer":
                case "Satellite":
                case "Kite":
                    CatalogVehicle(body, spec, p);
                    break;
                case "Robot":
                    Box(body, "Painted torso", p.Main, V(0,.02f,0), V(.60f,.56f,.51f), .15f);
                    Ring(body, "Chest bezel", p.Trim, V(0,.04f,-.259f), .114f,.022f, V(90,0,0));
                    Orb(body, "Chest lens", "Glass", V(0,.04f,-.259f), V(.18f,.18f,.09f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Orb(body, "Shoulder", p.Dark, V(side*.30f,.12f,0), V(.23f,.23f,.25f));
                        Rod(body, "Arm", "Chrome", V(side*.32f,.12f,0), V(side*.46f,-.13f,-.13f), .095f);
                        Orb(body, "Mitten", p.Trim, V(side*.46f,-.12f,-.13f), V(.16f,.17f,.15f));
                        Box(body, "Shoe", p.Dark, V(side*.165f,-.29f,-.05f), V(.27f,.15f,.41f), .065f);
                    }
                    break;
                case "Dome":
                case "Globe":
                case "Balloon":
                    Orb(body, "Painted shell", p.Main, V(0,.13f,0), V(.73f,.82f,.66f));
                    Ring(body, "Equatorial band", p.Trim, V(0,.10f,0), .348f, .031f, default, V(1,1,.92f));
                    for (int i = 0; i < 6; i++)
                    {
                        float angle = i * Mathf.PI / 3;
                        Orb(body, "Enamel inlay", p.Dark, V(Mathf.Sin(angle)*.303f,.27f,Mathf.Cos(angle)*.286f), V(.125f,.112f,.125f));
                    }
                    Drum(body, "Bronze foot", "Copper", V(0,-.29f,0), .54f, .16f);
                    break;
                case "Cup":
                    Lathe(body, "Glazed vessel", p.Main, Vector3.zero,
                        new[] {(-.31f,.01f),(-.31f,.28f),(-.27f,.29f),(-.21f,.26f),(.16f,.39f),(.23f,.40f),(.24f,.36f),(.18f,.35f),(-.20f,.22f),(-.22f,.01f)});
                    Ring(body, "Cup handle", p.Trim, V(.36f,-.02f,0), .20f,.043f, V(90,0,0), V(.8f,1,1));
                    Ring(body, "Glaze lip", "Porcelain", V(0,.23f,0), .385f,.018f);
                    break;
                case "Clock":
                case "Instrument":
                    Box(body, "Lacquered case", p.Dark, V(0,0,0), V(.67f,.64f,.42f), .13f);
                    Drum(body, "Dial", "Porcelain", V(0,.02f,-.228f), .49f,.09f,V(90,0,0));
                    Ring(body, "Dial bezel", p.Trim, V(0,.02f,-.286f), .235f,.030f,V(90,0,0));
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6;
                        Orb(body, "Dial index", p.Dark, V(.187f*Mathf.Sin(a),.02f+.187f*Mathf.Cos(a),-.28f), V(.021f,.026f,.021f));
                    }
                    break;
                default:
                    CatalogBuilding(body, spec, p);
                    break;
            }
        }

        void CatalogTower(Transform t, ToyMechanism spec, CatalogPalette p)
        {
            bool rocket = spec.BodyShape == "Rocket";
            bool volcano = spec.BodyShape == "Volcano";
            float high = volcano ? .35f : .52f;
            Lathe(t, "Turned tower", p.Main, Vector3.zero,
                new[] {(-.34f,0f),(-.34f,.33f),(-.27f,.36f),(-.10f,volcano?.37f:.31f),(.17f,volcano?.20f:.28f),(high,.21f),(high+.02f,.16f),(high-.015f,0f)});
            Ring(t, "Plinth trim", p.Trim, V(0,-.22f,0), .337f,.027f);
            Ring(t, "Top seam", p.Trim, V(0,high-.06f,0), .229f,.021f);
            for (int i = 0; i < 2; i++)
            {
                float y = -.08f + i * .25f;
                Orb(t, "Recessed round window", volcano ? "Flame" : "Glass", V(0,y,-.28f), V(.185f,.148f,.092f));
                Ring(t, "Window rim", p.Dark, V(0,y,-.314f), .092f,.020f,V(90,0,0), V(1,1,.8f));
            }
            if (!rocket) return;
            for (int sign = -1; sign <= 1; sign += 2)
                PlateShape(t, "Stabilizer", p.Dark, V(sign*.27f,-.17f,.05f),
                    new[] {new Vector2(-.12f,-.20f),new Vector2(.16f,-.20f),new Vector2(.01f,.19f)}, .085f);
        }

        void CatalogVehicle(Transform t, ToyMechanism spec, CatalogPalette p)
        {
            string kind = spec.BodyShape;
            bool air = kind is "Aircraft" or "Airship" or "Kite";
            bool boat = kind == "Boat";
            bool saucer = kind == "Saucer";
            Vector3 shell = boat || air ? V(.55f,.41f,1.05f) : saucer ? V(1.02f,.29f,.93f) : V(.72f,.43f,.83f);
            if (kind is "Satellite" or "Rover" or "Cart" or "Engine")
                Box(t,"Pressed chassis",p.Main,V(0,-.045f,0),shell,.15f);
            else Orb(t, "Streamlined hull", p.Main, V(0,-.045f,0), shell);
            Orb(t,"Underside",p.Dark,V(0,-.17f,0),V(shell.x*.97f,.16f,shell.z*.91f));
            if (boat || saucer) Ring(t,"Hull belt",p.Trim,V(0,.025f,0),shell.x*.49f,.021f,default,V(1,1,shell.z/shell.x));
            for (int side = -1; side <= 1; side += 2)
            {
                Orb(t,"Running lamp",side < 0 ? "Amber" : "Cyan",V(side*.22f,.025f,-shell.z*.43f),V(.105f,.08f,.065f));
                if (air)
                    Box(t,"Fixed wing",p.Dark,V(side*.37f,-.035f,.08f),V(.50f,.105f,.34f),.048f,V(0,side*19,side*9));
                if (!boat && !air && !saucer && kind != "Satellite" && spec.ShapeA != "Axle" && spec.ShapeB != "Axle")
                    for (int axle = -1; axle <= 1; axle += 2)
                        CatalogWheel(t, V(side*.357f,-.228f,axle*.28f),.153f,p);
            }
            if (air || kind is "Rover" or "Engine")
                Orb(t,"Windscreen","Glass",V(0,.164f,-.18f),V(.35f,.19f,.34f));
        }

        void CatalogBuilding(Transform t, ToyMechanism spec, CatalogPalette p)
        {
            string kind = spec.BodyShape;
            if (kind is "Gate" or "Carousel")
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(t,"Post",p.Main,V(side*.31f,.03f,0),V(.17f,.76f,.30f));
                    Orb(t,"Post finial",p.Trim,V(side*.31f,.44f,0),V(.23f,.23f,.23f));
                }
                Box(t,"Lintel",p.Dark,V(0,.31f,.015f),V(.75f,.14f,.23f));
                Box(t,"Footing",p.Dark,V(0,-.37f,0),V(.86f,.12f,.57f));
                return;
            }
            Box(t,"Rounded structure",p.Main,V(0,-.015f,0),V(.69f,.71f,.65f),.095f);
            Box(t,"Foundation",p.Dark,V(0,-.35f,0),V(.82f,.13f,.76f));
            if (kind == "Fossil")
            {
                for (int i = 0; i < 11; i++)
                {
                    float a = i * .52f;
                    float radius = .03f + i * .018f;
                    Orb(t,"Exposed fossil","Porcelain",V(Mathf.Sin(a)*radius,.015f+Mathf.Cos(a)*radius,-.34f),V(.092f,.068f,.06f));
                }
                return;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Box(t,"Window frame",p.Trim,V(side*.19f,.095f,-.335f),V(.20f,.25f,.054f),.021f);
                Box(t,"Window glass",kind == "Greenhouse" ? "Cyan" : "Glass",V(side*.19f,.095f,-.362f),V(.153f,.194f,.035f),.015f);
                Rod(t,"Sash",p.Trim,V(side*.19f,-.005f,-.381f),V(side*.19f,.20f,-.381f),.022f);
            }
        }
    }
}
