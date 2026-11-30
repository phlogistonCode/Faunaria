using UnityEngine;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        void Tram(Transform bus, Transform current, Transform wheels)
        {
            Box(bus,"Bluegreen coach","Deep teal",V(0,-.002f,0),V(1.53f,.59f,.565f),.145f);
            Box(bus,"Ivory window band","Cream",V(0,.136f,0),V(1.56f,.38f,.572f),.142f);
            Box(bus,"Rounded roof","Porcelain",V(0,.344f,.012f),V(1.48f,.179f,.555f),.080f);
            Box(bus,"Red belt stripe","Red",V(0,-.226f,0),V(1.57f,.083f,.583f),.032f);
            Box(bus,"Roof lamp box","Gold",V(-.37f,.437f,0),V(.35f,.10f,.258f),.035f);
            for (int side=-1;side<=1;side+=2)
            {
                for(int window=0;window<6;window++)
                {
                    float x=-.559f+window*.224f;
                    Box(bus,"Window trim","Brass",V(x,.145f,.285f*side),V(.200f,.244f,.027f),.013f);
                    Box(bus,"Smoked window","Glass",V(x,.150f,.301f*side),V(.163f,.206f,.027f),.013f);
                    Box(bus,"Interior lamp","Amber",V(x-.035f,.213f,.317f*side),V(.055f,.032f,.009f),.007f);
                    Box(bus,"Lower window panel","Teal",V(x,-.064f,.282f*side),V(.179f,.112f,.021f),.010f);
                }
                Box(bus,"Handrail","Chrome",V(-.454f,-.042f,.316f*side),V(.038f,.191f,.048f),.018f);
                Box(bus,"Door step","Brass",V(-.455f,-.264f,.309f*side),V(.273f,.039f,.085f),.013f);
            }
            var front=Node(bus,"Front controls",V(-.751f,0,0));
            front.localEulerAngles=V(0,90,0);
            Box(front,"Front windscreen frame","Gold",V(0,.15f,-.018f),V(.415f,.276f,.044f),.044f);
            for (int side=-1;side<=1;side+=2)
            {
                Box(front,"Curved front pane","Glass",V(.094f*side,.157f,-.050f),V(.162f,.225f,.045f),.022f,V(0,side*7,0));
                Jewel(front,"Headlamp",V(.148f*side,-.141f,-.032f),.104f,"Brass","Glow");
            }
            Box(front,"Buffer","Brass",V(0,-.25f,-.02f),V(.243f,.052f,.078f),.024f);
            var back=Node(bus,"Rear lights",V(.749f,0,0));
            back.localEulerAngles=V(0,-90,0);
            Jewel(back,"Tail light",V(-.132f,-.138f,-.03f),.077f,"Copper","Red");
            Jewel(back,"Tail light",V(.132f,-.138f,-.03f),.077f,"Copper","Red");
            Box(current,"Collector mounting","Deep teal",V(.075f,.434f,0),V(.38f,.086f,.236f),.04f);
            for(int side=-1;side<=1;side+=2)
            {
                Rod(current,"Lower collector arm","Wine",V(-.104f,.465f,.071f*side),V(.134f,.611f,.08f*side),.038f);
                Rod(current,"Upper collector arm","Red",V(.134f,.611f,.08f*side),V(.313f,.726f,.053f*side),.040f);
                Orb(current,"Collector hinge","Brass",V(.134f,.611f,.08f*side),V(.08f,.08f,.08f));
            }
            Rod(current,"Current shoe","Gold",V(.32f,.728f,-.152f),V(.32f,.728f,.152f),.061f);
            Box(wheels,"Wheel chassis","Black",V(0,-.332f,0),V(1.31f,.161f,.424f),.055f);
            for(int ax=-1;ax<=1;ax+=2)
            {
                Rod(wheels,"Through axle","Chrome",V(.445f*ax,-.404f,-.286f),V(.445f*ax,-.404f,.286f),.074f);
                for(int side=-1;side<=1;side+=2)
                {
                    Drum(wheels,"Wheel tire","Black",V(.445f*ax,-.396f,.228f*side),.248f,.120f,FaceForward);
                    Drum(wheels,"Wheel rim","Chrome",V(.445f*ax,-.396f,.296f*side),.188f,.042f,FaceForward);
                    Orb(wheels,"Wheel center","Brass",V(.445f*ax,-.396f,.323f*side),V(.082f,.082f,.035f));
                }
            }
            Pivot(current,V(.135f,.54f,0)); Pivot(wheels,V(0,-.353f,0));
        }

        void Helmet(Transform head, Transform crown, Transform collar)
        {
            Orb(head,"Lower shell","Deep teal",V(0,-.163f,.029f),V(1.12f,.82f,1.035f));
            Orb(head,"Visor gold rim","Brass",V(0,-.075f,-.416f),V(1.057f,.715f,.453f));
            Orb(head,"Blue visor rim","Blue",V(0,-.074f,-.473f),V(1.003f,.660f,.387f));
            Orb(head,"Curved dark visor","Glass",V(0,-.075f,-.524f),V(.913f,.559f,.350f));
            Orb(head,"Visor reflection","Chrome",V(-.211f,.086f,-.665f),V(.229f,.061f,.026f),V(0,12,20));
            for(int sign=-1;sign<=1;sign+=2)
            {
                Drum(head,"Helmet hinge","Copper",V(sign*.532f,-.112f,.069f),.316f,.104f,FaceSide);
                Drum(head,"Hinge ring","Gold",V(sign*.591f,-.112f,.069f),.251f,.063f,FaceSide);
                Drum(head,"Hinge cap","Blue",V(sign*.629f,-.112f,.069f),.139f,.043f,FaceSide);
            }
            var domeProfile = new (float y, float radius)[]
                {(.112f,.516f),(.13f,.55f),(.207f,.551f),(.33f,.527f),(.47f,.454f),(.56f,.352f),(.638f,.222f),(.666f,.087f),(.677f,0)};
            Lathe(crown,"Blue dome","Blue",V(0,0,.028f),domeProfile);
            Ring(crown,"Dome rim","Chrome",V(0,.164f,.028f),.541f,.028f);
            for(int i=-1;i<=1;i++)
            {
                float at=i*.083f;
                var strip=Grid(4,48,(u,v)=>
                {
                    float x=at+(u-.5f)*(i==0?.090f:.045f);
                    float z=(v*2-1)*Mathf.Sqrt(.539f*.539f-x*x);
                    float radius=Mathf.Sqrt(x*x+z*z);
                    for(int row=domeProfile.Length-1;row>2;row--)
                    {
                        var (highY, inner)=domeProfile[row];
                        var (lowY, outer)=domeProfile[row-1];
                        if(radius>outer) continue;
                        float y=Mathf.Lerp(highY,lowY,Mathf.InverseLerp(inner,outer,radius));
                        return V(x,y+.010f,z+.028f);
                    }
                    return V(x,.22f,z+.028f);
                },true);
                Form(crown,"Painted dome stripe",KeepMesh(strip),i==0?"Cream":"Red",default,Vector3.one,default);
            }
            Ring(collar,"Neck seal","Black",V(0,-.476f,0),.432f,.060f);
            Lathe(collar,"Ivory collar","Cream",default,new (float,float)[]
                {(-.624f,.339f),(-.605f,.455f),(-.521f,.471f),(-.443f,.432f),(-.415f,.385f)});
            Ring(collar,"Brass latch ring","Brass",V(0,-.575f,0),.457f,.024f);
            Box(collar,"Breather housing","Porcelain",V(0,-.412f,-.478f),V(.395f,.245f,.148f),.065f);
            for(int i=0;i<3;i++)
                Box(collar,"Breather slot","Navy",V(0,-.369f-i*.053f,-.556f),V(.243f,.022f,.018f),.008f);
            Pivot(crown,V(0,.369f,.028f)); Pivot(collar,V(0,-.497f,0));
        }

        void Antenna(Transform building, Transform antenna, Transform floor)
        {
            Box(building,"Station house","Deep teal",V(0,-.319f,0),V(.878f,.567f,.733f),.100f);
            Box(building,"Tin house trim","Cream",V(0,-.195f,-.303f),V(.775f,.30f,.153f),.040f);
            Box(building,"Amber control window","Amber",V(-.121f,-.236f,-.389f),V(.332f,.145f,.027f),.013f);
            for(int i=0;i<3;i++)
                Box(building,"Window mullion","Copper",V(-.20f+i*.085f,-.236f,-.406f),V(.016f,.142f,.016f),.006f);
            Box(building,"Station roof","Brass",V(0,-.007f,0),V(.932f,.100f,.76f),.047f);
            Drum(building,"Bearing table","Teal",V(-.072f,.081f,.043f),.481f,.105f);
            Ring(building,"Bearing gear","Gold",V(-.072f,.119f,.043f),.234f,.024f);
            for(int i=0;i<6;i++) Orb(building,"Roof rivet","Gold",V(-.310f+.12f*i,.018f,-.304f),V(.040f,.045f,.040f));
            Drum(building,"Beacon mast","Chrome",V(.342f,.152f,.198f),.057f,.322f);
            Jewel(building,"Beacon",V(.342f,.319f,.198f),.116f,"Copper","Amber");
            Box(floor,"Plinth","Cream",V(0,-.621f,0),V(.946f,.143f,.765f),.066f);
            for(int side=-1;side<=1;side+=2)
                Rod(floor,"Ladder rail","Brass",V(.256f+side*.062f,-.66f,-.459f),V(.248f+side*.062f,-.049f,-.365f),.027f);
            for(int i=0;i<5;i++)
                Rod(floor,"Ladder rung","Gold",V(.189f,-.570f+.105f*i,-.441f+.018f*i),
                    V(.306f,-.570f+.105f*i,-.441f+.018f*i),.025f);
            Box(antenna,"Gimbal","Copper",V(-.073f,.169f,.046f),V(.318f,.18f,.212f),.065f);
            Rod(antenna,"Antenna mount","Chrome",V(-.079f,.15f,.044f),V(-.153f,.457f,.084f),.167f);
            var dish=Node(antenna,"Dish axis",V(-.183f,.48f,.076f));
            dish.localEulerAngles=V(-58,12,25);
            Lathe(dish,"Parabolic reflector","Gold",default,new (float,float)[]
                {(-.097f,0),(-.092f,.138f),(-.052f,.274f),(.028f,.436f),(.107f,.524f),(.135f,.526f),
                    (.108f,.472f),(.032f,.335f),(-.019f,.227f),(-.045f,.104f),(-.05f,0)});
            Ring(dish,"Reflector rim","Copper",V(0,.128f,0),.522f,.023f);
            Ring(dish,"Concentric seam","Brass",V(0,.035f,0),.340f,.013f);
            for(int i=0;i<3;i++)
            {
                float angle=i*2*Mathf.PI/3;
                Rod(dish,"Feed support","Copper",V(Mathf.Cos(angle)*.324f,.040f,Mathf.Sin(angle)*.324f),
                    V(0,.376f,0),.043f);
            }
            Drum(dish,"Feed housing","Chrome",V(0,.318f,0),.130f,.187f);
            Orb(dish,"Feed lamp","Red",V(0,.417f,0),V(.156f,.137f,.156f));
            Pivot(antenna,V(-.172f,.432f,.058f)); Pivot(floor,V(0,-.560f,0));
        }

        void Station(Transform core, Transform tower, Transform ring)
        {
            Lathe(core,"Central habitat","Deep teal",default,new (float,float)[]
                {(-.538f,.055f),(-.487f,.146f),(-.374f,.198f),(-.261f,.208f),(-.125f,.252f),(.138f,.251f),(.186f,.166f)});
            Ring(core,"Gold central belt","Gold",V(0,-.084f,0),.249f,.039f);
            Box(core,"Central access","Cream",V(0,-.127f,-.249f),V(.154f,.226f,.075f),.034f);
            Jewel(core,"Hatch window",V(0,-.107f,-.299f),.098f,"Copper","Glass");
            Lathe(tower,"Observatory","Cream",default,new (float,float)[]
                {(.16f,.166f),(.194f,.286f),(.358f,.291f),(.410f,.256f),(.432f,.214f),(.542f,.136f),(.563f,.079f),(.566f,0)});
            Ring(tower,"Observatory roof","Teal",V(0,.425f,0),.237f,.041f);
            Rivets(tower,.201f,.279f,10,"Gold");
            Rod(tower,"Tower antenna","Brass",V(0,.522f,0),V(0,.717f,0),.055f);
            Orb(tower,"Tower antenna lamp","Amber",V(0,.742f,0),V(.096f,.116f,.096f));
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                var site=Node(tower,"Tower pane",V(Mathf.Sin(a)*.268f,.303f,-Mathf.Cos(a)*.268f));
                site.localEulerAngles=V(0,-a*Mathf.Rad2Deg,0);
                Box(site,"Glowing window","Amber",default,V(.114f,.080f,.029f),.014f);
            }

            Ring(ring,"Habitat ring","Cream",V(0,-.084f,0),.588f,.122f);
            Ring(ring,"Outer brass trim","Gold",V(0,-.125f,0),.681f,.026f);
            Ring(ring,"Inner rail","Deep teal",V(0,-.039f,0),.500f,.036f);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5;
                var sector=Node(ring,"Habitat bay",V(Mathf.Sin(a)*.626f,-.066f,-Mathf.Cos(a)*.626f));
                sector.localEulerAngles=V(0,-a*Mathf.Rad2Deg,0);
                Box(sector,"Bay module",i%3==0?"Red":i%3==1?"Teal":"Cream",V(0,.019f,0),V(.209f,.183f,.234f),.065f);
                for(int window=-1;window<=1;window+=2)
                    Box(sector,"Bay window","Amber",V(window*.049f,.037f,-.124f),V(.045f,.066f,.020f),.010f);
                if (i%2==0)
                {
                    Rod(ring,"Truss","Chrome",V(Mathf.Sin(a)*.22f,-.075f,-Mathf.Cos(a)*.22f),sector.localPosition,.072f);
                    Rod(sector,"Beacon","Copper",V(0,.098f,.03f),V(0,.246f,.03f),.031f);
                    Orb(sector,"Marker","Red",V(0,.253f,.03f),V(.066f,.065f,.066f));
                }
            }
            Pivot(tower,V(0,.355f,0)); Pivot(ring,V(0,-.083f,0));
        }

        void Probe(Transform sphere, Transform fins, Transform exhaust)
        {
            Orb(sphere,"Copper pressure globe","Copper",V(-.144f,.02f,0),V(.83f,.84f,.80f),V(0,18,-18));
            Ring(sphere,"Equator","Brass",V(-.144f,.02f,0),.409f,.021f,V(9,0,-13));
            Ring(sphere,"Longitude","Gold",V(-.144f,.02f,0),.404f,.015f,V(81,44,0));
            var lens=Node(sphere,"Camera mount",V(-.276f,.035f,-.333f));
            lens.localEulerAngles=V(-2,18,0);
            Jewel(lens,"Blue reconnaissance lens",V(0,0,-.050f),.379f,"Gold","Glass");
            Ring(lens,"Lens collar","Copper",V(0,0,-.094f),.166f,.027f,FaceForward);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                Orb(lens,"Bezel stud","Chrome",V(Mathf.Sin(a)*.178f,Mathf.Cos(a)*.178f,-.08f),V(.031f,.031f,.021f));
            }
            Jewel(sphere,"Status light",V(.071f,.142f,-.34f),.108f,"Brass","Cyan");
            for(int i=0;i<5;i++)
                Orb(sphere,"Equator stud","Gold",V(-.353f+i*.105f,-.129f,-.35f+Mathf.Abs(i-2)*.017f),V(.035f,.035f,.035f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                Vector3 mount=V(-.004f,.287f*sign,.138f);
                Vector3 end=V(.622f,.62f*sign,.305f);
                Rod(fins,"Whip antenna","Copper",mount,end,.039f);
                Orb(fins,"Antenna tip","Gold",end,V(.076f,.076f,.076f));
                Rod(fins,"Secondary antenna","Chrome",V(.095f,.235f*sign,-.148f),V(.733f,.400f*sign,-.187f),.029f);
            }
            var booster=Node(exhaust,"Booster axis",V(.252f,-.047f,.075f));
            booster.localEulerAngles=V(0,0,-78);
            Lathe(booster,"Booster casing","Brass",default,new (float,float)[]
                {(-.122f,.199f),(-.083f,.219f),(.115f,.188f),(.158f,.213f),(.204f,.232f),(.235f,.190f),(.235f,.098f)});
            Ring(booster,"Copper engine cuff","Red",V(0,.089f,0),.187f,.025f);
            Lathe(booster,"Frozen flame","Flame",default,new (float,float)[]
                {(.214f,.120f),(.302f,.171f),(.435f,.141f),(.567f,.103f),(.740f,.048f),(.826f,0)});
            Lathe(booster,"Inner flame","Amber",V(0,.005f,-.047f),new (float,float)[]
                {(.230f,.078f),(.312f,.122f),(.428f,.102f),(.555f,.074f),(.702f,.02f),(.747f,0)});
            for(int i=0;i<3;i++)
            {
                var streak=Node(booster,"Flame fin",V(0,.305f,0));
                streak.localEulerAngles=V(0,120*i,0);
                PlateShape(streak,"Streak","Glow",default,new [] {new Vector2(.029f,0f),new Vector2(.13f,.047f),
                    new Vector2(.105f,.215f),new Vector2(.017f,.363f)},.031f);
            }
            Pivot(fins,V(.202f,0,.154f)); Pivot(exhaust,V(.410f,-.013f,.082f));
        }
    }
}

