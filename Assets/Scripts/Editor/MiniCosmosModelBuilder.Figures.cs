using UnityEngine;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        static readonly Vector3 FaceForward = new Vector3(90, 0, 0);
        static readonly Vector3 FaceSide = new Vector3(0, 0, 90);

        static void Pivot(Transform part, Vector3 pivot)
        {
            foreach (Transform child in part) child.localPosition -= pivot;
            part.localPosition = pivot;
        }

        void Jewel(Transform t, string name, Vector3 at, float width, string surround, string glass)
        {
            Drum(t, name + " bezel", surround, at, width, .052f, FaceForward);
            Orb(t, name + " glass", glass, at + V(0, 0, -.032f), V(width*.80f, width*.80f, width*.28f));
            Orb(t, name + " reflection", "Porcelain", at + V(-width*.13f, width*.15f, -width*.13f-.032f),
                V(width*.16f, width*.11f, width*.052f), V(0, 0, -27));
        }

        void Rivets(Transform t, float y, float radius, int count, string metal)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * 2 * Mathf.PI / count;
                Orb(t, "Rivet", metal, V(Mathf.Cos(a)*radius,y,Mathf.Sin(a)*radius), V(.047f,.047f,.047f));
            }
        }

        void Robot(Transform body, Transform head, Transform boots)
        {
            Box(body,"Enameled body","Deep teal",V(0,-.06f,0),V(.71f,.69f,.46f),.12f);
            Box(body,"Carved front","Teal",V(0,-.046f,-.103f),V(.65f,.59f,.324f),.09f);
            Box(body,"Gauge frame","Brass",V(0,.067f,-.272f),V(.47f,.31f,.052f),.075f);
            Box(body,"Gauge dial","Cream",V(0,.076f,-.304f),V(.39f,.24f,.028f),.055f);
            Box(body,"Gauge needle","Wine",V(.027f,.071f,-.321f),V(.028f,.13f,.013f),.013f,V(0,0,-48));
            Orb(body,"Needle center","Gold",V(0,.034f,-.328f),V(.067f,.067f,.029f));
            for (int i=0;i<5;i++)
            {
                float angle = (36 + i*27)*Mathf.Deg2Rad;
                Box(body,"Gauge mark","Copper",V(Mathf.Cos(angle)*.149f,.034f+Mathf.Sin(angle)*.14f,-.32f),
                    V(.013f,.036f,.009f),.004f,V(0,0,36+i*27-90));
            }
            string[] buttons = { "Amber", "Red", "Cyan" };
            for (int i=0;i<3;i++) Jewel(body,"Control",V(.143f*(i-1),-.184f,-.264f),.087f,"Brass",buttons[i]);
            Drum(body,"Socket","Brass",V(0,.286f,0),.284f,.08f);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Orb(body,"Shoulder hinge","Chrome",V(.395f*sign,.145f,0),V(.22f,.22f,.21f));
                Rod(body,"Upper arm","Teal",V(.43f*sign,.1f,0),V(.53f*sign,-.114f,0),.147f);
                Orb(body,"Elbow","Brass",V(.53f*sign,-.114f,0),V(.165f,.16f,.16f));
                Rod(body,"Forearm","Chrome",V(.53f*sign,-.12f,0),V(.575f*sign,-.282f,-.07f),.185f);
                Ring(body,"Claw","Chrome",V(.575f*sign,-.306f,-.092f),.080f,.031f,FaceForward,V(.91f,1.03f,1.1f));
                Box(body,"Claw grip","Black",V(.577f*sign,-.306f,-.084f),V(.062f,.068f,.041f),.022f);
            }
            Rod(body,"Key spindle","Brass",V(-.32f,-.02f,.109f),V(-.651f,-.02f,.109f),.079f);
            Ring(body,"Wind-up key","Gold",V(-.685f,.079f,.109f),.093f,.027f,FaceForward);
            Ring(body,"Wind-up key","Gold",V(-.685f,-.119f,.109f),.083f,.025f,FaceForward);
            Box(head,"Head shell","Teal",V(0,.575f,0),V(.80f,.55f,.48f),.14f);
            Box(head,"Face surround","Gold",V(0,.568f,-.230f),V(.697f,.444f,.10f),.10f);
            Box(head,"Porcelain face","Porcelain",V(0,.568f,-.287f),V(.618f,.378f,.054f),.082f);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Jewel(head,"Glass eye",V(.152f*sign,.602f,-.319f),.181f,"Blue","Glass");
                Drum(head,"Red earpiece","Red",V(sign*.424f,.58f,-.005f),.19f,.083f,FaceSide);
                Drum(head,"Rivet","Gold",V(sign*.473f,.58f,-.005f),.081f,.026f,FaceSide);
                Orb(head,"Cheek","Copper",V(sign*.195f,.480f,-.315f),V(.053f,.027f,.014f));
            }
            Vector3 last = V(-.077f,.501f,-.324f);
            for (int i=1;i<=6;i++)
            {
                float x = -.077f + .154f*i/6;
                Vector3 next = V(x,.471f+.030f*Mathf.Pow(x/.077f,2),-.324f);
                Rod(head,"Smile","Navy",last,next,.018f);
                last=next;
            }
            Drum(head,"Antenna foot","Brass",V(.012f,.849f,0),.203f,.058f);
            Rod(head,"Antenna","Chrome",V(.012f,.868f,0),V(-.027f,1.019f,0),.058f);
            Orb(head,"Antenna lamp","Red",V(-.031f,1.071f,0),V(.164f,.164f,.164f));
            for (int sign=-1;sign<=1;sign+=2)
            {
                Drum(boots,"Ankle","Chrome",V(.192f*sign,-.484f,0),.21f,.218f);
                Box(boots,"Boot","Red",V(.197f*sign,-.602f,-.048f),V(.311f,.188f,.425f),.074f);
                Box(boots,"Boot sole","Wine",V(.197f*sign,-.686f,-.053f),V(.319f,.062f,.437f),.028f);
                Box(boots,"Toe plate","Copper",V(.197f*sign,-.61f,-.23f),V(.22f,.088f,.071f),.029f);
            }
            Pivot(head,V(0,.556f,0)); Pivot(boots,V(0,-.596f,0));
        }

        void Rocket(Transform body, Transform nose, Transform engine)
        {
            Lathe(body,"Ivory fuselage","Porcelain",default,new (float,float)[]
            {
                (-.57f,.20f),(-.52f,.255f),(-.34f,.314f),(-.08f,.355f),(.17f,.346f),(.41f,.31f),(.62f,.24f)
            });
            Ring(body,"Scribed seam","Copper",V(0,-.206f,0),.336f,.012f);
            Ring(body,"Scribed seam","Brass",V(0,.40f,0),.312f,.014f);
            Ring(body,"Tail cuff","Chrome",V(0,-.522f,0),.253f,.028f);
            Ring(body,"Porthole gasket","Deep teal",V(0,.177f,-.335f),.168f,.038f,FaceForward);
            Jewel(body,"Porthole",V(0,.177f,-.375f),.317f,"Brass","Glass");
            for (int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                Orb(body,"Window screw","Gold",V(.166f*Mathf.Cos(a),.177f+.166f*Mathf.Sin(a),-.383f),V(.026f,.026f,.018f));
            }
            Box(body,"Nameplate","Brass",V(0,-.038f,-.351f),V(.156f,.048f,.016f),.012f);
            Rivets(body,.40f,.312f,8,"Gold");
            Rivets(body,-.38f,.295f,6,"Brass");
            Lathe(nose,"Red nose cone","Red",default,new (float,float)[]
                {(.59f,.242f),(.64f,.239f),(.76f,.196f),(.91f,.128f),(1.005f,.050f),(1.039f,0)});
            Ring(nose,"Nose coupling","Chrome",V(0,.599f,0),.24f,.025f);
            Rivets(nose,.615f,.245f,8,"Brass");
            Lathe(engine,"Exhaust bell","Chrome",default,new (float,float)[]
                {(-.78f,.16f),(-.79f,.237f),(-.75f,.243f),(-.655f,.184f),(-.55f,.174f),(-.52f,.211f),(-.50f,.195f)});
            Drum(engine,"Nozzle throat","Black",V(0,-.775f,0),.31f,.027f);
            Ring(engine,"Heat ring","Copper",V(0,-.718f,0),.217f,.016f);
            var fin = new[] {new Vector2(.234f,-.33f),new Vector2(.324f,-.361f),new Vector2(.451f,-.491f),
                new Vector2(.55f,-.728f),new Vector2(.512f,-.800f),new Vector2(.409f,-.742f),new Vector2(.232f,-.586f)};
            for(int i=0;i<3;i++) PlateShape(engine,"Swept fin","Red",default,fin,.145f,V(0,30+i*120,0));
            Pivot(nose,V(0,.785f,0)); Pivot(engine,V(0,-.627f,0));
        }

        void Satellite(Transform bus, Transform left, Transform right)
        {
            Box(bus,"Instrument bus","Gold",V(0,0,0),V(.62f,.48f,.56f),.115f);
            Box(bus,"Rear panel","Copper",V(0,-.01f,.263f),V(.44f,.308f,.078f),.048f);
            Box(bus,"Front frame","Brass",V(0,-.018f,-.267f),V(.50f,.37f,.085f),.045f);
            Jewel(bus,"Survey camera",V(0,0,-.326f),.295f,"Chrome","Glass");
            for (int side=-1;side<=1;side+=2)
            {
                Jewel(bus,"Status lamp",V(.169f*side,-.151f,-.304f),.048f,"Copper","Cyan");
                Rod(bus,"Leg","Chrome",V(.17f*side,-.218f,0),V(.277f*side,-.485f,-.119f),.061f);
                Orb(bus,"Landing foot","Brass",V(.277f*side,-.485f,-.12f),V(.137f,.069f,.141f));
            }
            Drum(bus,"Hat","Brass",V(0,.23f,0),.337f,.077f);
            Orb(bus,"Antenna housing","Gold",V(0,.29f,0),V(.317f,.26f,.32f));
            Rod(bus,"Antenna","Chrome",V(0,.33f,0),V(0,.532f,0),.039f);
            Orb(bus,"Antenna lamp","Amber",V(0,.567f,0),V(.096f,.096f,.096f));
            SolarPanel(left,-1); SolarPanel(right,1);
        }

        void SolarPanel(Transform part, int sign)
        {
            float x = .753f*sign;
            Rod(part,"Panel hinge","Chrome",V(sign*.28f,.014f,0),V(sign*.55f,.014f,0),.084f);
            Drum(part,"Copper coupling","Copper",V(sign*.389f,.014f,0),.116f,.106f,FaceSide);
            Box(part,"Solar panel edge","Gold",V(x,.024f,0),V(.66f,.414f,.102f),.047f);
            Box(part,"Panel backing","Blue",V(x,.024f,-.046f),V(.616f,.366f,.045f),.022f);
            for (int col=0;col<6;col++)
            for (int row=0;row<3;row++)
                Box(part,"Solar cell",(row+col)%3==2 ? "Blue" : "Panel blue",
                    V(x+(col-2.5f)*.099f,.024f+(row-1)*.112f,-.071f),V(.089f,.100f,.013f),.006f);
            for (int i=0;i<3;i++)
                Rod(part,"Conductive line","Chrome",V(x-.289f,-.082f+i*.109f,.052f),V(x+.289f,-.082f+i*.109f,.052f),.012f);
            Pivot(part,V(x,.024f,0));
        }

        void Puppy(Transform suit, Transform helmet, Transform paws)
        {
            Orb(suit,"Teal pressure suit","Teal",V(0,-.243f,.035f),V(.79f,.88f,.69f));
            Orb(suit,"Chest fabric","Fur",V(0,-.265f,-.279f),V(.578f,.632f,.251f));
            Orb(suit,"Pack","Deep teal",V(0,-.14f,.343f),V(.582f,.698f,.405f));
            Ring(suit,"Neck brace","Chrome",V(0,.111f,.012f),.377f,.057f);
            Ring(suit,"Red gasket","Red",V(0,.159f,.008f),.381f,.041f);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Box(suit,"Backpack strap","Wine",V(.242f*sign,-.11f,-.258f),V(.10f,.461f,.096f),.034f,V(5,0,sign*14));
                Box(suit,"Buckle","Gold",V(.219f*sign,-.155f,-.323f),V(.131f,.109f,.039f),.025f);
                Orb(paws,"Paw","Fur",V(.236f*sign,-.615f,-.252f),V(.365f,.332f,.433f));
                for (int j=0;j<3;j++)
                    Orb(paws,"Toe","Porcelain",V(.236f*sign+(j-1)*.085f,-.646f,-.416f),V(.107f,.139f,.132f));
                Orb(paws,"Rear paw","Fawn",V(.325f*sign,-.538f,.139f),V(.294f,.366f,.437f));
            }
            Jewel(suit,"Chest badge",V(0,-.155f,-.399f),.169f,"Gold","Amber");
            Orb(helmet,"Rear helmet shell","Porcelain",V(0,.516f,.114f),V(1.032f,1.052f,.891f));
            Orb(helmet,"Puppy head","Fawn",V(0,.473f,-.191f),V(.784f,.786f,.694f));
            Orb(helmet,"Cream muzzle","Fur",V(0,.336f,-.48f),V(.512f,.325f,.272f));
            Orb(helmet,"Nose","Black",V(0,.378f,-.625f),V(.227f,.143f,.117f));
            Orb(helmet,"Nose highlight","Porcelain",V(-.043f,.413f,-.678f),V(.079f,.028f,.021f));
            Orb(helmet,"Mouth","Wine",V(0,.265f,-.59f),V(.211f,.080f,.046f));
            Orb(helmet,"Tongue","Red",V(.018f,.25f,-.612f),V(.111f,.103f,.042f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                Orb(helmet,"Floppy ear","Tan",V(.363f*sign,.531f,-.222f),V(.216f,.435f,.175f),V(0,0,sign*24));
                Orb(helmet,"Eye","Black",V(.161f*sign,.54f,-.51f),V(.151f,.184f,.095f));
                Orb(helmet,"Eye catchlight","Porcelain",V(.16f*sign-.023f,.579f,-.554f),V(.044f,.057f,.025f));
                Drum(helmet,"Helmet fastener","Brass",V(.507f*sign,.464f,.041f),.206f,.070f,FaceSide);
                Drum(helmet,"Hinge cap","Copper",V(.552f*sign,.464f,.041f),.133f,.033f,FaceSide);
            }
            Ring(helmet,"Open visor frame","Brass",V(0,.473f,-.285f),.449f,.047f,FaceForward,V(1f,1,1.03f));
            Orb(helmet,"Helmet stripe","Red",V(0,.998f,.031f),V(.244f,.108f,.58f));
            Pivot(helmet,V(0,.54f,-.027f)); Pivot(paws,V(0,-.561f,-.119f));
        }

        void Globe(Transform stand, Transform dome, Transform foot)
        {
            Lathe(stand,"Green base","Deep teal",default,new (float,float)[]
                {(-.526f,.335f),(-.493f,.423f),(-.283f,.385f),(-.24f,.438f),(-.19f,.424f),(-.166f,.39f)});
            Ring(stand,"Lower gold bezel","Brass",V(0,-.48f,0),.417f,.027f);
            Ring(stand,"Upper gold bezel","Gold",V(0,-.220f,0),.434f,.032f);
            for (int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/3;
                var stamp = Node(stand,"Belt fitting",V(Mathf.Sin(a)*.404f,-.351f,-Mathf.Cos(a)*.404f));
                stamp.localEulerAngles=V(0,-a*Mathf.Rad2Deg,0);
                Jewel(stamp,"Medallion",default,.108f,"Brass","Amber");
            }
            Orb(dome,"Violet glass sphere","Night violet",V(0,.269f,0),V(.999f,.999f,.999f));
            Ring(dome,"Meridian","Lavender",V(0,.269f,0),.497f,.014f,V(42,28,12));
            Ring(dome,"Equatorial engraving","Brass",V(0,.269f,0),.50f,.012f,V(11,-11,-22));
            Orb(dome,"Gold planet","Amber",V(.031f,.320f,-.481f),V(.334f,.334f,.125f),V(0,-13,-18));
            Ring(dome,"Planet orbit","Gold",V(.041f,.318f,-.555f),.242f,.024f,V(64,-9,19),V(1.12f,1,.88f));
            for(int i=0;i<27;i++)
            {
                float y=(i+.5f)/27*1.88f-.94f, a=i*2.3999632f;
                float r=Mathf.Sqrt(1-y*y);
                Vector3 normal=V(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r);
                if (normal.z<-.82f && normal.y<.43f && normal.y>-.23f) continue;
                Vector3 at=V(0,.269f,0)+normal*.493f;
                float size=i%4==0 ? .064f : .037f;
                Orb(dome,"Inlaid star",i%3==0 ? "Cyan" : "Glow",at,V(size,size,size*.72f));
            }
            Drum(dome,"Finial pedestal","Brass",V(0,.765f,0),.229f,.056f);
            Orb(dome,"Finial","Gold",V(0,.849f,0),V(.134f,.164f,.134f));
            Ring(foot,"Lower frame","Chrome",V(0,-.532f,0),.34f,.037f);
            for(int i=0;i<3;i++)
            {
                float a=(i+.14f)*2*Mathf.PI/3;
                Orb(foot,"Brass foot","Brass",V(Mathf.Cos(a)*.313f,-.565f,Mathf.Sin(a)*.313f),V(.192f,.157f,.176f));
            }
            Pivot(dome,V(0,.273f,0)); Pivot(foot,V(0,-.545f,0));
        }
    }
}

