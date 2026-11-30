using UnityEngine;

namespace Faunaria.Editor
{
    public sealed partial class MiniCosmosModelBuilder
    {
        void BuildWater(Transform model, Transform body, Transform stage)
        {
            Casting(body,"Enamel watering chassis",Jade,V(0,-.028f,0),V(.52f,.52f,.39f),.103f);
            Casting(body,"Apron with pockets",Pearl,V(0,-.049f,-.204f),V(.32f,.312f,.049f),.047f);
            for(int side=-1;side<=1;side+=2)
            {
                Casting(body,"Rubber boots",Moss,V(side*.149f,-.349f,-.048f),V(.22f,.165f,.305f),.055f);
                Rod(body,"Wrist bracket",Copper,V(side*.245f,.066f,0),V(side*.41f,-.01f,-.087f),.079f);
                Orb(body,"Glove",Pearl,V(side*.41f,-.036f,-.11f),V(.125f,.125f,.142f));
            }
            var head=Split(model,1,V(0,.237f,0),Vector3.up,.164f);
            Orb(head,"Porcelain head",Pearl,V(0,.113f,-.027f),V(.324f,.275f,.29f));
            Ring(head,"Sun hat rim",Honey,V(0,.187f,0),.18f,.025f);
            Orb(head,"Sun hat",Wood,V(0,.225f,0),V(.326f,.141f,.296f));
            for(int i=-1;i<=1;i+=2) Orb(head,"Enamel eye",Coal,V(i*.062f,.12f,-.155f),V(.034f,.047f,.039f));
            Vector3 pivot=V(.405f,-.032f,-.134f);
            var can=Split(model,2,pivot,V(.64f,.1f,-.77f),.130f);
            Lathe(can,"Glazed can",Jade,V(.138f,-.06f,-.025f),new[]{(-.12f,0f),(-.12f,.14f),(-.07f,.147f),(.075f,.133f),(.10f,.104f),(.107f,.089f),(.06f,.087f),(.04f,0f)});
            Ring(can,"Can filler rim",Honey,V(.138f,.041f,-.025f),.106f,.014f);
            var handle=Split(model,3,pivot+V(.123f,.065f,-.04f),Vector3.up,.084f);
            Ring(handle,"Raised hoop grip",Copper,V(0,.065f,0),.112f,.020f,V(0,0,90));
            var spout=Split(model,4,pivot+V(.245f,-.102f,-.045f),V(.90f,.16f,-.41f),.092f);
            Rod(spout,"Spout tube",Jade,Vector3.zero,V(.155f,.075f,-.048f),.067f);
            Orb(spout,"Sprayer rose",Honey,V(.166f,.084f,-.049f),V(.097f,.054f,.110f),V(0,0,-32));
            for (int i=0;i<3;i++)
            {
                var pot=Node(stage,"Pot "+i,V(-.46f+i*.43f,-.44f,-.324f));
                Lathe(pot,"Terracotta",i==1?Copper:Wood,Vector3.zero,
                    new[]{(0f,0f),(0f,.127f),(.021f,.129f),(.143f,.158f),(.172f,.148f),(.167f,.128f),(.081f,.099f),(.061f,0f)});
                Ring(pot,"Glazed pot rim",Honey,V(0,.16f,0),.144f,.017f);
                Drum(pot,"Soil",Coal,V(0,.126f,0),.241f,.037f);
                var plant=Node(pot,"Plant",V(0,.13f,0));
                Rod(plant,"Seedling stem",Moss,Vector3.zero,V(0,.205f,0),.019f);
                Orb(plant,"First leaf",Moss,V(-.052f,.15f,0),V(.131f,.062f,.071f),V(0,0,-27));
                Orb(plant,"Second leaf",Jade,V(.049f,.198f,0),V(.126f,.060f,.063f),V(0,0,29));
            }
            var water=Node(stage,"Stream");
            Rod(water,"Visible water",BlueGlass,Vector3.zero,V(0,-.28f,0),.028f);
        }

        void BuildMelody(Transform model, Transform body, Transform stage)
        {
            Lathe(body,"Oak foot",Wood,V(0,-.467f,0),new[]{(0f,0f),(0f,.42f),(.08f,.43f),(.13f,.34f),(.13f,0f)});
            Ring(body,"Brass footer",Honey,V(0,-.397f,0),.411f,.027f);
            var petals=Split(model,1,V(0,.105f,.15f),V(0,.88f,.47f),.151f);
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2/5;
                Orb(petals,"Enamel petal",i%2==0?Rust:Copper,V(.234f*Mathf.Sin(a),.179f,.195f*Mathf.Cos(a)-.15f),
                    V(.318f,.409f,.186f),V(11,i*72,-14));
            }
            var bowl=Split(model,2,V(0,-.338f,0),Vector3.up,.199f);
            Lathe(bowl,"Raised flower cup",Jade,Vector3.zero, new[]{(0f,0f),(0f,.29f),(.09f,.36f),(.203f,.36f),(.229f,.335f),(.203f,.315f),(.045f,.259f),(.035f,0f)});
            var comb=Split(model,3,V(0,-.112f,-.219f),Vector3.back,.136f);
            Casting(comb,"Comb foot",Honey,Vector3.zero,V(.477f,.076f,.081f));
            for(int i=-2;i<=2;i++)
                Rod(comb,"Tuned spring",Pearl,V(i*.084f,0,-.019f),V(i*.084f,.016f,.106f+.017f*i),.022f);
            var shaft=Split(model,4,V(-.255f,-.054f,.041f),Vector3.left,.123f);
            Rod(shaft,"Drum axle",Honey,Vector3.zero,V(.519f,0,0),.042f);
            var bellows=Split(model,5,V(.284f,-.205f,-.005f),Vector3.right,.090f);
            for(int i=0;i<4;i++)
                Casting(bellows,"Bellows fold",Rust,V(.013f,-.060f+i*.031f,0),V(.142f,.020f,.14f));
            var drum=Split(model,6,V(0,-.046f,.049f),Vector3.up,.153f);
            Drum(drum,"Music cylinder",Copper,Vector3.zero,.236f,.495f,V(0,0,90));
            for(int i=-1;i<=1;i+=2) Ring(drum,"End ring",Honey,V(i*.228f,0,0),.115f,.015f,V(0,0,90));
            var sockets=Node(stage,"Music sockets",V(0,.05f,-.029f));
            for (int i=0;i<3;i++)
            for (int j=0;j<3;j++)
            {
                Vector3 at=V(-.145f+.145f*i,.008f*j,-.12f+.076f*j);
                var hole=Node(sockets,$"Hole {i} {j}",at);
                Drum(hole,"Black socket",Coal,Vector3.zero,.052f,.017f);
                Orb(hole,"Pin head",j==i?Jade:Rust,V(0,.038f,0),V(.052f,.057f,.052f));
            }
        }
    }
}
