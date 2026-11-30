using Faunaria.Core;
using UnityEngine;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        void CatalogCreature(Transform t, ToyMechanism spec, CatalogPalette colors)
        {
            string kind = spec.BodyShape;
            var p = kind switch
            {
                "Fox" or "Squirrel" or "Seahorse" or "Crab" => new CatalogPalette("Fawn", "Tan", colors.Trim),
                "Badger" or "Penguin" or "Raccoon" => new CatalogPalette("Ivory blue", "Navy", colors.Trim),
                "Bee" => new CatalogPalette("Gold", "Black", colors.Trim),
                "Rabbit" or "Goat" or "Walrus" => new CatalogPalette("Porcelain", "Tan", colors.Trim),
                "Ladybug" => new CatalogPalette("Red", "Black", colors.Trim),
                _ => colors
            };
            bool marine = kind is "Ray" or "Jelly" or "Octopus" or "Seahorse";
            bool reptile = kind is "Turtle" or "Triceratops" or "Stegosaur" or "Longneck" or "Raptor" or "Pterosaur";
            bool longneck = kind == "Longneck";
            bool bird = kind is "Penguin" or "Owl" or "Bird";
            if (marine || kind is "Snail" or "Crab")
            {
                CatalogAquatic(t, spec, p);
                return;
            }
            if (reptile && kind != "Turtle")
            {
                CatalogDinosaur(t, spec, p);
                return;
            }
            Vector3 body = longneck || reptile ? V(.62f,.53f,.85f) : kind is "Crab" or "Ray" ? V(.80f,.42f,.63f) : V(.66f,.69f,.65f);
            Orb(t, "Sculpted body", p.Main, V(0,-.035f,.045f), body);
            Orb(t, "Belly", "Fur", V(0,-.13f,-body.z*.40f), V(.41f,.42f,.14f));
            if (kind is "Bee" or "Ladybug" or "Turtle" or "Hedgehog")
            {
                Orb(t,"Back",p.Main,V(0,.10f,.21f),V(.70f,.53f,.59f));
                for (int i = -2; i <= 2; i++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 at = V(side*.205f,.288f+(.02f*(2-Mathf.Abs(i))),.18f+i*.105f);
                        if (kind == "Hedgehog")
                            Orb(t,"Quill",p.Dark,at,V(.094f,.22f,.09f),V(25,0,side*-32));
                        else Orb(t,"Back marking",p.Dark,at,V(.094f,.036f,.095f));
                    }
            }
            if (kind == "Bee")
                for (int band = 0; band < 3; band++)
                    Ring(t, "Bee abdominal stripe", p.Dark, V(0, .015f, .06f + band * .11f), .27f - band * .023f,
                        .023f, V(90, 0, 0), V(1.13f, 1, 1));
            if (kind is "Badger" or "Raccoon")
                for (int side = -1; side <= 1; side += 2)
                    Orb(t, "Facial stripe", p.Dark, V(side * .13f, .20f, -.43f), V(.13f, .22f, .07f), V(0, 0, side * 22));
            int legs = kind is "Crab" or "Jelly" or "Octopus" ? 4 : reptile ? 2 : 1;
            for (int side = -1; side <= 1; side += 2)
            {
                string limb = p.Dark;
                for (int leg = 0; leg < legs; leg++)
                {
                    float z = -.17f + leg * (legs == 2 ? .43f : .134f);
                    Vector3 foot = V(side * (.24f + (legs >= 4 ? .09f : 0)), -.333f, z - .076f);
                    Orb(t, marine ? "Tentacle" : "Limb", limb,V(side*.23f,-.19f,z),V(.18f,.32f,.14f),V(17,0,side*(marine ? 31 : 12)));
                    Orb(t,"Foot",p.Main,foot,V(.216f,.135f,.205f));
                }
                if (legs == 1 && !longneck)
                    Orb(t,bird ? "Wing" : "Arm",p.Dark,V(side*.312f,-.115f,-.12f),V(.16f,.32f,.17f),V(27,0,side*19));
            }
            if (reptile || kind is "Raccoon" or "Fox" or "Squirrel")
            {
                Orb(t,"Tail",p.Dark,V(.09f,-.07f,.48f),V(.20f,.23f,.48f),V(-23,23,0));
                Orb(t,"Tail tip","Fur",V(.145f,.024f,.65f),V(.147f,.145f,.18f));
            }
            if (spec.Key.StartsWith("bakery-", System.StringComparison.Ordinal))
            {
                Orb(t, "Baker apron", "Porcelain", V(0, -.102f, -.325f), V(.40f, .34f, .084f));
                Rod(t, "Apron tie", p.Trim, V(-.27f, -.185f, -.251f), V(.27f, -.185f, -.251f), .026f);
                Orb(t, "Apron pocket", p.Trim, V(.061f, -.119f, -.364f), V(.135f, .099f, .023f));
            }
            if (spec.ShapeA == "Head" || spec.ShapeB == "Head") return;
            Vector3 head = V(0, longneck ? .58f : .225f, longneck ? -.25f : -.26f);
            if (longneck) Orb(t,"Long neck",p.Main,V(0,.34f,-.24f),V(.22f,.63f,.24f),V(10,0,0));
            if (kind == "Seahorse") head += V(0,.12f,0);
            CatalogFace(t, head, kind, p, spec.ShapeA != "Ears" && spec.ShapeB != "Ears");
        }

        void CatalogFace(Transform t, Vector3 at, string kind, CatalogPalette p, bool ears)
        {
            bool beak = kind is "Bird" or "Penguin" or "Owl" or "Pterosaur";
            bool longMuzzle = kind is "Fox" or "Goat" or "Seahorse" or "Raptor" or "Puppy";
            Orb(t,"Head",p.Main,at,V(.49f,.43f,.42f));
            Orb(t,"Forehead sheen",p.Main,at+V(0,.11f,-.046f),V(.37f,.27f,.34f));
            for (int side=-1; side<=1; side+=2)
            {
                if (ears && kind is not ("Ray" or "Jelly" or "Octopus" or "Penguin" or "Seahorse"))
                {
                    float height = kind == "Rabbit" ? .29f : .167f;
                    Orb(t,"Ear",p.Dark,at+V(side*.167f,.19f,0),V(.135f,height,.121f),V(0,0,-side*18));
                    Orb(t,"Ear lining",p.Trim,at+V(side*.168f,.20f,-.040f),V(.070f,height*.70f,.065f),V(0,0,-side*18));
                }
                Vector3 eye = at + V(side*.104f,.046f,-.177f);
                Orb(t,"Eye surround","Fur",eye,V(.129f,.133f,.091f));
                Orb(t,"Eye","Black",eye+V(0,0,-.040f),V(.070f,.089f,.052f));
                Orb(t,"Eye reflection","Porcelain",eye+V(-.015f,.02f,-.062f),V(.023f,.025f,.022f));
                Orb(t,"Cheek",p.Trim,at+V(side*.143f,-.056f,-.16f),V(.116f,.073f,.054f));
            }
            if (beak)
                Orb(t,"Beak","Gold",at+V(0,-.057f,-.200f),V(.137f,.085f,.20f));
            else
            {
                Orb(t,"Muzzle","Fur",at+V(0,-.073f,-.182f),V(.223f,.14f,longMuzzle?.25f:.109f));
                Orb(t,"Nose",p.Dark,at+V(0,-.037f,longMuzzle?-.297f:-.235f),V(.083f,.057f,.054f));
            }
        }

        void CatalogHelmet(Transform t, Vector3 at, ToyMechanism spec, CatalogPalette p)
        {
            Box(t, "Enamel helmet", p.Main, at + V(0, .14f, 0), V(.49f, .34f, .39f), .105f);
            Box(t, "Visor bezel", p.Trim, at + V(0, .143f, -.199f), V(.388f, .203f, .052f), .047f);
            Box(t, "Visor glass", "Glass", at + V(0, .143f, -.224f), V(.325f, .142f, .037f), .039f);
            for (int side = -1; side <= 1; side += 2)
            {
                Orb(t, "Visor light", "Cyan", at + V(side * .076f, .157f, -.247f), V(.061f, .071f, .022f));
                Drum(t, "Temple cap", "Chrome", at + V(side * .24f, .124f, 0), .118f, .074f, V(0, 0, 90));
            }
            Vector3 tip = at + V(.082f, .389f, .016f);
            Rod(t, "Antenna mast", "Brass", at + V(.044f, .272f, .016f), tip, .036f);
            Orb(t, "Antenna lamp", spec.Key == "festival-03" ? "Rose" : "Amber", tip, V(.073f, .073f, .073f));
        }

        void CatalogReptileHead(Transform t, Vector3 at, string kind, CatalogPalette p)
        {
            bool crested = kind == "Pterosaur";
            Vector3 center = at + V(0, .101f, -.074f);
            if (kind == "Longneck")
            {
                Rod(t, "Neck", p.Main, at, at + V(0, .40f, -.07f), .19f);
                center += V(0, .31f, -.057f);
            }
            Orb(t, "Skull", p.Main, center, V(.35f, .27f, .32f));
            Orb(t, "Snout", p.Main, center + V(0, -.038f, -.155f), V(.28f, .155f, crested ? .41f : .27f));
            Orb(t, "Lower jaw", "Fur", center + V(0, -.113f, -.128f), V(.25f, .08f, .32f));
            for (int side = -1; side <= 1; side += 2)
            {
                Orb(t, "Reptile eye", "Gold", center + V(side * .135f, .043f, -.091f), V(.092f, .10f, .089f));
                Orb(t, "Pupil", "Black", center + V(side * .166f, .043f, -.112f), V(.037f, .068f, .038f));
                Orb(t, "Nostril", p.Dark, center + V(side * .067f, .014f, -.239f), V(.052f, .035f, .032f));
            }
            if (crested)
                PlateShape(t, "Cranial crest", p.Trim, center + V(0, .143f, .053f), new[]
                { new Vector2(-.12f, -.03f), new Vector2(.24f, .17f), new Vector2(.13f, -.09f) }, .064f, V(0, 90, 0));
        }

        void CatalogDinosaur(Transform t, ToyMechanism spec, CatalogPalette p)
        {
            string kind = spec.BodyShape;
            bool bipeds = kind is "Raptor" or "Pterosaur";
            Orb(t, "Long sculpted body", p.Main, V(0, -.04f, .035f), V(.49f, .48f, .85f));
            Orb(t, "Belly scales", "Fur", V(0, -.21f, .035f), V(.39f, .16f, .63f));
            if (spec.ShapeA != "Head" && spec.ShapeB != "Head")
                CatalogReptileHead(t, V(0, .055f, -.35f), kind, p);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hip = V(side * .191f, -.102f, .161f);
                Orb(t, "Hind leg", p.Main, hip, V(.21f, .34f, .24f), V(21, 0, -side * 19));
                Orb(t, "Hind foot", p.Dark, hip + V(side * .049f, -.206f, -.046f), V(.179f, .114f, .248f));
                Orb(t, "Front leg", p.Main, V(side * .176f, bipeds ? -.085f : -.19f, -.22f),
                    bipeds ? V(.121f, .155f, .168f) : V(.15f, .278f, .18f));
                if (kind == "Triceratops")
                    Orb(t, "Frill", p.Trim, V(side * .166f, .21f, -.276f), V(.245f, .305f, .113f), V(0, side * 20, side * -20));
            }
            for (int i = 0; i < 6; i++)
            {
                float size = kind == "Stegosaur" && spec.ShapeA != "Plates" && spec.ShapeB != "Plates" ? .24f : .054f;
                Orb(t, "Dorsal scute", i % 2 == 0 ? p.Dark : p.Trim, V(0, .182f, -.26f + .105f * i),
                    V(.115f, size, .085f), V(-i * 7, 0, 0));
            }
        }

        void CatalogAquatic(Transform t, ToyMechanism spec, CatalogPalette p)
        {
            string kind = spec.BodyShape;
            if (kind == "Snail")
            {
                Orb(t, "Snail foot", p.Main, V(0, -.20f, .017f), V(.48f, .25f, .96f));
                Orb(t, "Raised chest", p.Main, V(0, -.047f, -.278f), V(.38f, .50f, .36f));
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 tip = V(side * .146f, .325f, -.32f);
                    Rod(t, "Eye stalk", p.Dark, V(side * .087f, .125f, -.29f), tip, .058f);
                    Orb(t, "Stalk eye", "Porcelain", tip, V(.119f, .12f, .111f));
                    Orb(t, "Stalk pupil", "Black", tip + V(0, .003f, -.049f), V(.06f, .069f, .038f));
                }
                return;
            }
            if (kind == "Seahorse")
            {
                Orb(t, "Seahorse body", p.Main, V(0, .01f, .04f), V(.36f, .61f, .51f), V(-28, 0, 0));
                Orb(t, "Seahorse neck", p.Main, V(0, .24f, -.09f), V(.25f, .45f, .28f), V(-20, 0, 0));
                CatalogReptileHead(t, V(0, .31f, -.15f), "Seahorse", p);
                for (int i = 0; i < 7; i++)
                {
                    float angle = -i * .48f;
                    Orb(t, "Tail coil", p.Trim, V(0, -.25f + Mathf.Sin(angle) * .16f, .29f + Mathf.Cos(angle) * .187f),
                        Vector3.one * (.156f - i * .013f));
                }
                return;
            }
            bool octopus = kind is "Octopus" or "Jelly";
            Orb(t, "Wide marine body", p.Main, V(0, .005f, .025f),
                octopus ? V(.56f, .51f, .57f) : V(.88f, .32f, .68f));
            if (spec.ShapeA != "Head" && spec.ShapeB != "Head")
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 eye = V(side * .142f, .081f, octopus ? -.25f : -.29f);
                    Orb(t, "Rounded eye", "Porcelain", eye, V(.135f, .12f, .108f));
                    Orb(t, "Pupil", "Black", eye + V(0, 0, -.045f), V(.065f, .071f, .047f));
                }
            if (kind == "Ray")
            {
                for (int side = -1; side <= 1; side += 2)
                    Orb(t, "Manta wing", p.Dark, V(side * .344f, -.06f, .064f), V(.66f, .101f, .48f), V(0, side * 29, side * 11));
                return;
            }
            for (int index = 0; index < 8; index++)
            {
                float angle = index * Mathf.PI / 4;
                for (int segment = 0; segment < 3; segment++)
                {
                    float radius = (octopus ? .225f : .35f) + segment * .090f;
                    Vector3 at = V(Mathf.Cos(angle) * radius, -.14f - segment * .056f, Mathf.Sin(angle) * radius);
                    Orb(t, "Segmented tentacle", index % 2 == 0 ? p.Trim : p.Dark, at, V(.16f, .138f, .161f));
                    if (octopus) Orb(t, "Suction cup", "Fur", at + V(0, -.045f, -.06f), V(.062f, .075f, .06f));
                }
            }
        }

        void CatalogWheel(Transform t, Vector3 center, float radius, CatalogPalette p)
        {
            Ring(t,"Rubber tread",p.Dark,center,radius,radius*.22f,V(0,0,90));
            Drum(t,"Wheel hub","Copper",center,radius*.70f,.075f,V(0,0,90));
            for (int i=0;i<6;i++)
            {
                float angle = i*Mathf.PI/3;
                Rod(t,"Spoke",p.Trim,center,center+V(0,Mathf.Sin(angle)*radius,Mathf.Cos(angle)*radius),radius*.19f);
                Orb(t,"Tread ridge",p.Dark,center+V(0,Mathf.Sin(angle)*radius*1.22f,Mathf.Cos(angle)*radius*1.22f),V(.092f,.038f,.035f));
            }
        }

        void BuildCatalogPart(Transform t, ToyMechanism spec, string shape, CatalogPalette p, Vector3 outward, int part)
        {
            Vector3 at = outward * .085f;
            float side = outward.x < -.4f ? -1 : 1;
            switch (shape)
            {
                case "Head":
                    if (spec.BodyShape is "Longneck" or "Pterosaur" or "Raptor")
                        CatalogReptileHead(t, at, spec.BodyShape, p);
                    else if (spec.BodyShape == "Robot")
                        CatalogHelmet(t, at, spec, p);
                    else CatalogFace(t, at+V(0,.103f,-.066f), spec.BodyShape, p, true);
                    break;
                case "Axle":
                case "Wheel":
                case "Roller":
                case "Gear":
                    if (spec.Key == "festival-04" && shape == "Wheel")
                    {
                        CatalogWheel(t, at, .375f, p);
                        CatalogWheel(t, at + V(.11f, 0, 0), .375f, p);
                        for (int j = 0; j < 6; j++)
                        {
                            float angle = j * Mathf.PI / 3;
                            Vector3 rod = at + V(0, .375f * Mathf.Sin(angle), .375f * Mathf.Cos(angle));
                            Rod(t, "Gondola hanger", "Brass", rod, rod + V(.11f, 0, 0), .038f);
                        }
                        break;
                    }
                    CatalogWheel(t, at, shape == "Wheel" ? .231f : .171f,
                        shape == "Gear" ? new CatalogPalette("Gold","Copper","Brass") : p);
                    if (shape == "Axle")
                    {
                        Rod(t,"Axle", "Chrome", at,at+V(.28f*side,0,0), .079f);
                        CatalogWheel(t, at+V(.28f*side,0,0), .171f,p);
                    }
                    break;
                case "Wing":
                case "Flippers":
                case "Fin":
                case "Panel":
                case "Rudder":
                case "Plates":
                case "Fringe":
                    for (int i=0; i<(shape is "Fringe" or "Plates" ? 4 : 3); i++)
                    {
                        Vector3 start = at+V(side*.09f,-.006f+i*.070f,.019f*i);
                        Orb(t,shape,p.Main,start+V(side*.116f,0,0),V(.32f-i*.031f,.10f,.095f),V(0,0,side*(33-i*17)));
                        Rod(t,"Ridge",p.Trim,start,start+V(side*(.21f-i*.024f),.031f,-.017f),.023f);
                    }
                    break;
                case "Sails":
                case "Propeller":
                    Transform rotor = Node(t, "Rotor", at);
                    rotor.localRotation = Quaternion.FromToRotation(Vector3.back, outward);
                    Drum(rotor,"Rotor hub","Brass",Vector3.zero,.137f,.20f,V(90,0,0));
                    int blades = shape == "Sails" ? 4 : 3;
                    for (int i=0;i<blades;i++)
                    {
                        var blade = Node(rotor, "Blade");
                        blade.localEulerAngles = V(0,0,i*360f/blades);
                        Rod(blade,"Spar",p.Dark,V(0,.025f,0),V(0,.347f,0),.049f);
                        Box(blade,"Cambered tip",p.Trim,V(.042f,.235f,-.024f),V(.142f,.225f,.072f),.03f,V(0,12,7));
                        Box(blade,"Blade inlay","Porcelain",V(.064f,.25f,-.063f),V(.044f,.13f,.020f),.010f);
                    }
                    break;
                case "Lens":
                case "Glass":
                case "Dish":
                    var normal = outward;
                    Vector3 rotation = Quaternion.FromToRotation(Vector3.up, normal).eulerAngles;
                    Ring(t,"Lens rim",p.Trim,at,.164f,.025f,rotation);
                    Orb(t,"Curved optic",shape == "Dish" ? "Chrome":"Cyan",at,V(.29f,.112f,.29f),rotation);
                    if (shape == "Dish")
                    {
                        Rod(t,"Feed horn",p.Dark,at,at+normal*.22f,.058f);
                        Orb(t,"Receiver","Gold",at+normal*.22f,V(.084f,.086f,.084f));
                    }
                    break;
                case "Dome":
                case "Roof":
                case "Cone":
                case "Bell":
                case "Shell":
                case "Mushroom":
                    float peak = shape is "Cone" or "Bell" ? .29f : .19f;
                    if (spec.Key == "bakery-01" && shape == "Roof")
                    {
                        Drum(t, "Bonnet band", "Porcelain", at + V(0, .026f, 0), .287f, .09f);
                        for (int j = 0; j < 6; j++)
                        {
                            float angle = j * Mathf.PI / 3;
                            Orb(t, "Chef hat fold", "Porcelain",
                                at + V(.096f * Mathf.Sin(angle), .129f, .096f * Mathf.Cos(angle)), V(.178f, .167f, .174f));
                        }
                        break;
                    }
                    Lathe(t,"Moulded casing",p.Main,at,new[]{(-.025f,.05f),(0f,.205f),(.041f,.225f),(.080f,.196f),(peak*.81f,.113f),(peak,.04f),(peak,0f)});
                    Ring(t,"Rolled lip",p.Trim,at+V(0,.039f,0),.215f,.021f);
                    Orb(t,"Cap finial","Gold",at+V(0,peak+.019f,0),V(.094f,.087f,.092f));
                    if (shape == "Mushroom")
                        for(int i=0;i<5;i++)
                        {
                            float angle = i*Mathf.PI*2/5;
                            Orb(t,"Cap fleck","Porcelain",at+V(Mathf.Sin(angle)*.139f,.119f,Mathf.Cos(angle)*.139f),V(.062f,.036f,.061f));
                        }
                    break;
                case "Cabin":
                case "Crate":
                case "Tower":
                case "Dock":
                case "Foot":
                case "Tray":
                case "Door":
                case "Bag":
                    bool upright = shape is "Cabin" or "Tower" or "Door";
                    Vector3 dims = upright ? V(.36f,.32f,.28f) : V(.38f,.17f,.31f);
                    if (shape == "Door") dims.z = .078f;
                    Box(t,"Framed "+shape,p.Main,at,dims,.045f);
                    for (int i=-1;i<=1;i+=2)
                        Rod(t,"Reinforcement",p.Trim,at+V(i*dims.x*.39f,-dims.y*.54f,-dims.z*.52f),
                            at+V(i*dims.x*.39f,dims.y*.54f,-dims.z*.52f),.032f);
                    Box(t,"Recess",shape is "Cabin" or "Tower" ? "Glass" : p.Dark,at+V(0,0,-dims.z*.53f),
                        V(dims.x*.56f,dims.y*.52f,.047f),.018f);
                    Orb(t,"Latch","Gold",at+V(.045f,0,-dims.z*.64f),V(.057f,.060f,.042f));
                    break;
                case "Basket":
                case "WateringCan":
                case "Cup":
                case "Pie":
                    Lathe(t,"Round vessel",p.Main,at,new[]{(-.086f,0f),(-.086f,.122f),(.051f,.158f),(.081f,.17f),(.090f,.149f),(-.058f,.098f),(-.058f,0f)});
                    Ring(t,"Vessel rim",p.Trim,at+V(0,.081f,0),.162f,.018f);
                    if (shape == "Pie")
                    {
                        Orb(t,"Filling","Rose",at+V(0,.065f,0),V(.285f,.047f,.285f));
                        for (int i=-1;i<=1;i++)
                            Rod(t,"Lattice","Fur",at+V(-.10f,.10f,i*.058f),at+V(.10f,.10f,i*.058f),.025f);
                    }
                    else Ring(t,"Handle",p.Dark,at+V(side*.142f,.035f,0),.114f,.026f,V(90,0,0));
                    if (shape == "WateringCan")
                    {
                        Rod(t,"Spout",p.Main,at+V(-side*.14f,-.02f,0),at+V(-side*.30f,.128f,0),.080f);
                        Orb(t,"Sprinkler head","Chrome",at+V(-side*.30f,.128f,0),V(.12f,.075f,.115f));
                    }
                    break;
                case "Ring":
                case "Crank":
                case "Handle":
                case "Ribbon":
                case "Hook":
                    var plane = Quaternion.FromToRotation(Vector3.up, outward).eulerAngles;
                    Ring(t, "Grip loop", p.Trim, at, .126f,.032f, plane,V(1,1,shape=="Ribbon"?1.55f:1));
                    if (shape == "Crank")
                    {
                        Rod(t,"Crank arm","Chrome",at,at+V(0,.185f,0),.065f);
                        Orb(t,"Turning grip",p.Dark,at+V(0,.185f,-.071f),V(.11f,.09f,.19f));
                    }
                    if (shape == "Hook") Rod(t,"Shaft","Chrome",at+V(0,-.091f,0),at+V(0,.102f,0),.064f);
                    break;
                case "Tail":
                case "Horns":
                case "Ears":
                case "Claws":
                    for(int i=-1;i<=1;i+=2)
                    {
                        Vector3 point = at+V(i*.079f,.097f,-.018f);
                        Orb(t,shape,p.Main,point,V(.115f,.277f,.135f),V(-17,0,-i*24));
                        Orb(t,"Rounded tip",p.Trim,point+V(i*.045f,.093f,-.024f),V(.089f,.092f,.107f));
                    }
                    break;
                case "Flower":
                    Rod(t,"Stem",p.Dark,at,at+V(0,.21f,0),.058f);
                    for(int i=0;i<6;i++)
                    {
                        float angle = i*Mathf.PI/3;
                        Orb(t,"Petal",p.Trim,at+V(Mathf.Sin(angle)*.110f,.20f+Mathf.Cos(angle)*.110f,0),
                            V(.132f,.114f,.085f),V(0,0,-i*60));
                    }
                    Orb(t,"Pollen","Gold",at+V(0,.20f,-.052f),V(.136f,.138f,.076f));
                    break;
                case "Shovel":
                case "Mallet":
                case "Crane":
                case "Needle":
                    Vector3 tip = at+V(side*.024f,.258f,-.024f);
                    Rod(t,"Shaft",p.Trim,at,tip,shape=="Needle"?.035f:.059f);
                    if (shape == "Mallet") Drum(t,"Striker",p.Dark,tip,.136f,.235f,V(0,0,90));
                    else if (shape == "Shovel") Orb(t,"Pressed blade",p.Dark,tip,V(.162f,.194f,.060f));
                    else if (shape == "Crane") Rod(t,"Hook wire","Chrome",tip,tip+V(.157f,-.14f,0),.037f);
                    else Orb(t,"Pointer",p.Dark,tip,V(.068f,.131f,.042f));
                    break;
                case "Nozzle":
                case "Pipes":
                case "Drill":
                case "Probe":
                case "Spring":
                case "Clock":
                    Vector3 end = at + outward*.187f;
                    Rod(t,shape,p.Dark,at-outward*.045f,end,.112f);
                    Vector3 spin = Quaternion.FromToRotation(Vector3.up,outward).eulerAngles;
                    for (int i=0;i<4;i++)
                        Ring(t,"Rib",i%2 == 0 ? p.Trim : "Chrome",Vector3.Lerp(at,end,i/3f),.068f,.019f,spin);
                    Orb(t,"Tip",shape is "Probe" or "Clock" ? "Cyan" : p.Main,end,V(.134f,.133f,.132f));
                    break;
                default:
                    throw new System.ArgumentException("Unknown catalog part: "+shape);
            }
        }
    }
}
