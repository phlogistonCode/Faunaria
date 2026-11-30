using System;
using System.Linq;
using Faunaria.Core;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        [MenuItem("Collectorria/Generate bespoke assembly toys")]
        public static void BuildBespokeModels()
        {
            EnsurePreviewRenderer();
            EnsureFolder(Models);
            EnsureFolder(Data + "/Meshes");
            EnsureFolder(Data + "/Materials");
            EnsureFolder(Data + "/Textures");
            var maker = new MiniCosmosModelBuilder { _sphere = Primitive(PrimitiveType.Sphere), _cylinder = Primitive(PrimitiveType.Cylinder) };
            maker.DefineStarterPalette();
            foreach (var design in BespokeAssembly.Designs) maker.BuildBespokeToy(design);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("COLLECTORRIA_BESPOKE_MODELS " + BespokeAssembly.Designs.Length);
        }

        public static void BuildAndExportBespokeModels()
        {
            BuildBespokeModels();
            ExportAssemblySprites(EggAlbum.Toys.Where(toy => BespokeAssembly.For(toy.ModelKey) != null));
        }

        void BuildBespokeToy(BespokeAssembly design)
        {
            string key = design.Key;
            _meshPath = $"{Data}/Meshes/{key}.asset";
            if (AssetDatabase.LoadMainAssetAtPath(_meshPath) == null)
                AssetDatabase.CreateAsset(new Mesh { name = key }, _meshPath);
            _savedMeshes = AssetDatabase.LoadAllAssetsAtPath(_meshPath).OfType<Mesh>().ToDictionary(mesh => mesh.name);
            _nextMesh = 0;
            var root = new GameObject(key);
            try
            {
                var model = root.transform;
                var body = Node(model, "Base");
                var upper = Node(model, "Built upper");
                var lower = Node(model, "Built lower");
                var stage = Node(model, "Play");
                switch (design.Finale)
                {
                    case BespokeFinale.Optics: LanternToy(body, upper, lower); BuildOptics(model, body, upper, lower, stage); break;
                    case BespokeFinale.Brake: SparkTrolley(body, upper, lower); BuildBrake(model, body, upper, lower, stage); break;
                    case BespokeFinale.Sluice: Sluice(body, upper, lower); BuildSluice(model, body, upper, lower, stage); break;
                    case BespokeFinale.Pilot: Mailboat(body, upper, lower); BuildPilot(model, body, upper, lower, stage); break;
                    case BespokeFinale.Balance: Mill(body, upper, lower); BuildBalance(model, body, upper, lower, stage); break;
                    case BespokeFinale.Signal: BeaconToy(body, upper, lower); BuildSignal(model, body, upper, lower, stage); break;
                    case BespokeFinale.Grip: PostCrab(body, upper, lower); BuildGrip(model, body, upper, lower, stage); break;
                    case BespokeFinale.Bolt: BuildCottage(model, body, stage); break;
                    case BespokeFinale.Water: BuildWater(model, body, stage); break;
                    case BespokeFinale.Melody: BuildMelody(model, body, stage); break;
                }
                Object.DestroyImmediate(upper.gameObject);
                Object.DestroyImmediate(lower.gameObject);
                stage.gameObject.SetActive(false);
                for (int part = 1; part <= design.Parts.Length; part++)
                    if (model.Find(BespokeAssembly.NodeName(part))?.GetComponentInChildren<MeshRenderer>() == null)
                        throw new InvalidOperationException($"{key} has no part {part}");
                if (PrefabUtility.SaveAsPrefabAsset(root, $"{Models}/{key}.prefab") == null)
                    throw new InvalidOperationException(key);
            }
            finally { Object.DestroyImmediate(root); }
        }

        Transform Split(Transform model, int number, Vector3 pivot, Vector3 outward, float diameter, params Transform[] pieces)
        {
            var part = Node(model, BespokeAssembly.NodeName(number), pivot);
            foreach (var piece in pieces)
                piece.SetParent(part, true);
            var marker = Node(model, BespokeAssembly.SocketName(number), pivot);
            marker.localRotation = Quaternion.LookRotation(outward, Mathf.Abs(outward.y) < .85f ? Vector3.up : Vector3.forward);
            marker.localScale = V(diameter, number % 2, 1);
            return part;
        }

        static Transform[] Children(Transform t) => t.Cast<Transform>().ToArray();

        Transform Track(Transform stage, string name, Vector3 at, Vector3 size, string paint)
        {
            var rail = Node(stage, name, at);
            Casting(rail, "Rail", paint, Vector3.zero, size, .018f);
            return rail;
        }

        void BuildOptics(Transform model, Transform body, Transform glass, Transform cap, Transform stage)
        {
            var rail = Node(body, "Lens rail");
            for (int side = -1; side <= 1; side += 2)
                Rod(rail, "Guide rod", Honey, V(-.16f,-.175f,side*.117f), V(.18f,-.175f,side*.117f), .042f);
            var lens = glass.Find("Eight panes of amber glass");
            foreach (var support in Children(glass))
                if (support != lens) support.SetParent(body, true);
            Split(model, 1, V(0,.42f,0), Vector3.up, .235f, Children(cap));
            Split(model, 2, V(0,-.17f,-.04f), V(0,.75f,-.65f), .19f, lens);
            var screen = Node(stage, "Projector", V(.47f,-.069f,.058f));
            Casting(screen, "Ivory optical target", Pearl, Vector3.zero,V(.43f,.39f,.045f));
            Orb(screen, "Projection half A", Amber, V(-.075f,0,-.03f),V(.082f,.17f,.012f),V(0,0,33));
            Orb(screen, "Projection half B", Amber, V(.074f,0,-.03f),V(.089f,.17f,.012f),V(0,0,-33));
            var star = Node(screen,"Star",V(0,0,-.037f));
            for (int i=0;i<6;i++)
                Orb(star,"Ray",Amber,Vector3.zero,V(.025f,.247f,.012f),V(0,0,i*30));
        }

        void BuildBrake(Transform model, Transform body, Transform crate, Transform axles, Transform stage)
        {
            Split(model, 1, V(0,-.145f,0), V(0,-.65f,-.76f), .19f, Children(axles));
            Split(model, 2, V(.055f,.073f,0), Vector3.up, .18f, Children(crate));
            Vector3 anchor = V(.28f,-.039f,-.322f);
            var brake = Split(model, 3, anchor, Vector3.back, .129f);
            Rod(brake,"Brake lever",Copper, Vector3.zero, V(.09f,.196f,-.014f),.045f);
            Orb(brake,"Red brake grip",Rust,V(.09f,.196f,-.014f),V(.087f,.079f,.082f));
            for (int side = -1; side <= 1; side += 2)
                Track(stage,"Brass track",V(0,-.42f,side*.312f),V(1.77f,.036f,.050f),Copper);
            for (int i=-4;i<=4;i++) Track(stage,"Sleeper",V(i*.203f,-.452f,0),V(.088f,.038f,.73f),Wood);
            Track(stage,"Rubber buffer",V(.94f,-.34f,0),V(.085f,.22f,.69f),Coal);
        }

        void BuildSluice(Transform model, Transform body, Transform gate, Transform wheel, Transform stage)
        {
            var tray = Split(model, 1, V(0,-.34f,-.22f),Vector3.back,.20f);
            Casting(tray,"Canal bed",Jade,V(0,-.045f,-.065f),V(.75f,.08f,.66f));
            for (int side=-1;side<=1;side+=2)
                Casting(tray,"Canal wall",Pearl,V(side*.374f,.037f,-.064f),V(.085f,.16f,.65f));
            Split(model, 2, V(0,.248f,-.07f),Vector3.back,.153f,Children(gate));
            var floats = Split(model,3,V(0,-.26f,-.218f),Vector3.up,.135f);
            for (int side=-1;side<=1;side+=2)
                Rod(floats,"Float rail",Honey,V(side*.24f,0,0),V(side*.24f,.36f,0),.018f);
            Split(model,4,V(.477f,.19f,.012f),Vector3.right,.175f,Children(wheel));
            for (int side=-1;side<=1;side+=2)
            {
                string suffix = side == -1 ? " A":" B";
                Track(stage,"Water"+suffix,V(side*.164f,-.273f,-.265f),V(.311f,.03f,.51f),BlueGlass);
                Drum(Node(stage,"Float"+suffix,V(side*.239f,-.17f,-.231f)),"Float cork",Honey,Vector3.zero,.094f,.065f);
            }
            Orb(Node(stage,"Boat",V(-.19f,-.23f,-.35f)),"Test skiff",Wood,Vector3.zero,V(.19f,.071f,.125f));
        }

        void BuildPilot(Transform model, Transform body, Transform cabin, Transform rudder, Transform stage)
        {
            Split(model,1,V(-.13f,.084f,0),Vector3.up,.19f,Children(cabin));
            var mail = Children(body).Where(node => node.name == "Mail sack" || node.name == "Envelope").ToArray();
            Split(model,2,V(.285f,.083f,.052f),Vector3.up,.148f,mail);
            var prop=Split(model,3,V(.475f,-.216f,-.05f),V(.63f,-.3f,-.77f),.13f);
            Drum(prop,"Propeller hub",Copper,Vector3.zero,.084f,.113f,V(0,0,90));
            for (int i=0;i<3;i++)
                Orb(prop,"Propeller blade",Honey,Vector3.zero,V(.03f,.204f,.047f),V(i*60,0,0));
            Split(model,4,V(.606f,-.043f,0),Vector3.right,.133f,Children(rudder));
            Track(stage,"Canal surface",V(0,-.31f,0),V(2.5f,.046f,1.68f),BlueGlass);
            Track(stage,"Dock",V(-1.03f,-.251f,-.24f),V(.32f,.10f,.71f),Wood);
            for(int i=0;i<2;i++)
            {
                Vector3 p=V(i==0?.25f:-.30f,-.24f,i==0?.29f:-.24f);
                Drum(stage,"Marker buoy",Rust,p,.119f,.12f);
                Ring(stage,"Buoy white band",Pearl,p,.054f,.017f);
            }
        }

        void BuildBalance(Transform model, Transform body, Transform sails, Transform roof, Transform stage)
        {
            Split(model,1,V(0,.55f,0),Vector3.up,.18f,Children(roof));
            var rotor=sails.Find("Sail spider");
            var blades=Children(rotor);
            Vector3 center = rotor.localPosition;
            Split(model,2, center+V(-.093f,.029f,-.008f),Vector3.back,.122f,blades[0],blades[2]);
            Split(model,3, center+V(.092f,-.029f,-.005f),Vector3.back,.129f,blades[1],blades[3]);
            Split(model,4,center,Vector3.back,.166f,Children(sails).Where(node=>node!=rotor).ToArray());
            var weight=Split(model,5,center+V(.143f,.145f,-.105f),Vector3.back,.085f);
            Drum(weight,"Sliding counterweight",Copper,Vector3.zero,.115f,.069f,V(90,0,0));
            Orb(weight,"Grip screw",Honey,V(0,0,-.058f),V(.063f,.063f,.068f));
            Ring(stage,"Test dial",Honey,center+V(0,0,-.085f),.202f,.012f,V(90,0,0));
            Orb(stage,"Heavy blade brass seam",Copper,center+V(.182f,.323f,-.028f),V(.092f,.11f,.051f));
        }

        void BuildSignal(Transform model, Transform body, Transform lens, Transform roof, Transform stage)
        {
            Split(model,1,V(0,.265f,-.025f),Vector3.up,.19f,Children(lens));
            Split(model,2,V(0,.59f,0),Vector3.up,.19f,Children(roof));
            var key=Split(model,3,V(.23f,-.44f,-.258f),V(.42f,.65f,-.62f),.116f);
            Casting(key,"Signal key base",Coal,V(.073f,.009f,-.053f),V(.26f,.064f,.143f));
            var switchLever=Node(key,"Telegraph Lever",V(.024f,.07f,-.053f));
            Rod(switchLever,"Contact spring",Honey,Vector3.zero,V(.149f,.021f,0),.038f);
            Orb(switchLever,"Telegraph cap",Rust,V(.139f,.024f,0),V(.108f,.064f,.092f));
            var lamp=Node(stage,"Beacon",V(0,.427f,-.194f));
            Orb(lamp,"Lens flash",Amber,Vector3.zero,V(.236f,.173f,.084f));
            var ship=Node(stage,"Reply",V(-.49f,-.42f,.041f));
            Casting(ship,"Reply ship",Wood,Vector3.zero,V(.34f,.085f,.175f));
            Orb(ship,"Ship lamp",Amber,V(0,.084f,-.036f),V(.102f,.095f,.085f));
        }

        void BuildGrip(Transform model, Transform body, Transform claws, Transform bag, Transform stage)
        {
            var pieces=Children(claws);
            Split(model,1,V(-.187f,-.064f,-.238f),V(-.46f,0,-.89f),.13f,pieces.Take(3).ToArray());
            var flap = bag.Find("Bag flap");
            Split(model,2,V(0,.151f,.081f),Vector3.up,.151f,Children(bag).Where(node=>node!=flap).ToArray());
            Split(model,3,V(0,.298f,-.077f),Vector3.back,.123f,flap);
            Split(model,4,V(.40f,.017f,-.389f),V(.52f,.18f,-.83f),.10f,pieces[5]);
            Split(model,5,V(.165f,-.07f,-.245f),V(.48f,0,-.87f),.134f,pieces[3],pieces[4]);
            var letter=Node(stage,"Letter",V(.386f,-.11f,-.45f));
            Envelope(letter,Vector3.zero,V(0,0,-11),.71f);
        }

        void BuildCottage(Transform model, Transform body, Transform stage)
        {
            Casting(body,"Cottage footing",Moss,V(0,-.428f,0),V(.96f,.10f,.68f));
            for(int side=-1;side<=1;side+=2)
            {
                Casting(body,"Bent jamb",Wood,V(side*.315f,-.051f,0),V(.21f,.69f,.56f));
                Rod(body,"Jamb beading",Honey,V(side*.214f,-.37f,-.284f),V(side*.214f,.25f,-.284f),.022f);
            }
            Casting(body,"Rear pantry wall",Wood,V(0,-.055f,.24f),V(.50f,.63f,.075f));
            Casting(body,"Roof saddle",Wood,V(0,.293f,.032f),V(.87f,.087f,.57f));
            for (int shelf=0;shelf<2;shelf++)
            {
                Casting(body,"Pantry shelf",Pearl,V(0,-.27f+shelf*.215f,.129f),V(.401f,.045f,.19f));
                for(int i=-1;i<=1;i++) Drum(body,"Preserve jar",i==0?Rust:Jade,V(i*.113f,-.209f+shelf*.215f,.103f),.079f,.091f);
            }
            var cap=Split(model,1,V(0,.336f,0),Vector3.up,.19f);
            Orb(cap,"Mushroom cap",Moss,V(0,.145f,0),V(1.14f,.40f,.88f));
            for(int i=0;i<8;i++)
            {
                float t=i*Mathf.PI/4;
                Orb(cap,"Bone enamel spot",Pearl,V(.438f*Mathf.Cos(t),.246f,.309f*Mathf.Sin(t)),V(.148f,.059f,.106f));
            }
            var door=Split(model,2,V(.197f,-.062f,-.286f),Vector3.back,.133f);
            Casting(door,"Arched plank door",Jade,V(-.192f,0,0),V(.392f,.57f,.067f),.06f);
            for(int i=1;i<4;i++) Rod(door,"Plank seam",Ocean,V(-i*.095f,-.239f,-.04f),V(-i*.095f,.232f,-.04f),.012f);
            var bolt=Split(model,3,V(-.04f,-.027f,-.347f),Vector3.back,.100f);
            Rod(bolt,"Deadbolt",Honey,V(-.21f,0,0),V(.135f,0,0),.048f);
            Orb(bolt,"Bolt pull",Copper,V(.07f,0,-.052f),V(.081f,.078f,.072f));
            for(int i=0;i<2;i++)
            {
                var pin=Node(stage,"Pin "+i,V(-.153f+i*.112f,-.04f,-.379f));
                Casting(pin,"Detent pin",i==0?Honey:Copper,Vector3.zero,V(.059f,.192f,.041f),.014f);
                Orb(pin,"Pin stud",Pearl,V(0,.064f,-.024f),V(.060f,.051f,.035f));
            }
            Orb(Node(stage,"Pantry light",V(0,.182f,.15f)),"Lamp",Amber,Vector3.zero,V(.126f,.14f,.092f));
        }
    }
}
