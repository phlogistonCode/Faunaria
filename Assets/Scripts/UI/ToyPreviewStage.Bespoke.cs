using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    sealed partial class ToyPreviewStage
    {
        Transform BespokeProp(string name) => _model.transform.Find("Play/" + name);
        Transform BespokePart(int part) => _workbenchParts[part].Node;
        Vector2 BespokePoint(string name) => ProjectSpatial(BespokeProp(name).position);
        Vector2 BespokeLocalPoint(Vector3 point) => ProjectSpatial(_model.transform.TransformPoint(point));

        public int PickBespokeAction(BespokePuzzle puzzle, Vector2 pointer)
        {
            switch (puzzle.Kind)
            {
                case BespokeFinale.Optics: return BespokeHit(2,pointer,36) ? 0 : -1;
                case BespokeFinale.Brake: return BespokeHit(3,pointer,52) ? 0 : -1;
                case BespokeFinale.Sluice:
                    if (BespokeHit(4,pointer,20)) return 0;
                    return BespokeHit(2,pointer,27) ? 1 : -1;
                case BespokeFinale.Pilot: return BespokeHit(4,pointer,64) ? 0 : -1;
                case BespokeFinale.Balance:
                    if (puzzle.Phase > 0 && BespokeHit(5,pointer,22)) return 1;
                    return BespokeHit(4,pointer,84) ? 0 : -1;
                case BespokeFinale.Signal: return BespokeHit(3,pointer,34) ? 0 : -1;
                case BespokeFinale.Grip: return BespokeHit(5,pointer,28) ? 0 : -1;
                case BespokeFinale.Bolt:
                    int closer = NearerProp(pointer,"Pin 0","Pin 1",23);
                    return closer >= 0 ? closer : BespokeHit(3,pointer,30) ? 2 : -1;
                case BespokeFinale.Water:
                    return BespokeHit(3,pointer,49) || BespokeHit(2,pointer,47) ? 0 : -1;
                case BespokeFinale.Melody:
                    int nearest = -1;
                    float distance = 17 * 17;
                    for (int i=0; i<3; i++)
                    for (int j=0; j<3; j++)
                    {
                        float next = (pointer - BespokePoint($"Music sockets/Hole {i} {j}")).sqrMagnitude;
                        if (next >= distance) continue;
                        distance = next;
                        nearest = 1 + i * 3 + j;
                    }
                    return nearest >= 0 ? nearest : BespokeHit(6,pointer,40) ? 0 : -1;
                default: return -1;
            }
        }

        bool BespokeHit(int part,Vector2 pointer,float margin) => HitSpatialPart(part,pointer) ||
            (pointer - SpatialPartCenter(part)).sqrMagnitude < margin * margin;

        int NearerProp(Vector2 pointer,string first,string second,float radius)
        {
            float a = (pointer - BespokePoint(first)).sqrMagnitude;
            float b = (pointer - BespokePoint(second)).sqrMagnitude;
            return Mathf.Min(a,b) > radius * radius ? -1 : a < b ? 0 : 1;
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);

        public void PoseBespokeFinale(BespokePuzzle puzzle)
        {
            _model.transform.Find("Play").gameObject.SetActive(true);
            float after = puzzle.Complete ? Mathf.Clamp01((puzzle.LastTime-puzzle.CompletedAt)/1.07f) : 0;
            switch (puzzle.Kind)
            {
                case BespokeFinale.Optics:
                    BespokePart(2).localPosition += P((puzzle.A - .63f)*.315f,0,0);
                    bool lit = puzzle.OpticsAligned;
                    var projector=BespokeProp("Projector");
                    projector.Find("Projection half A").localPosition = P(-.045f-(1-puzzle.A)*.095f,0,-.03f);
                    projector.Find("Projection half B").localPosition = P(.05f-(puzzle.A-.20f)*.205f,0,-.032f);
                    projector.Find("Projection half A").gameObject.SetActive(!lit);
                    projector.Find("Projection half B").gameObject.SetActive(!lit);
                    projector.Find("Star").gameObject.SetActive(lit);
                    break;
                case BespokeFinale.Brake:
                    ShiftBespokeToy(P(-.39f+.79f*puzzle.A, .065f*(1-puzzle.A),0), Quaternion.identity);
                    BespokePart(3).localRotation *= Quaternion.Euler(0,0,puzzle.Holding ? -34 : 0);
                    BespokePart(2).localRotation *= Quaternion.Euler(0,0,Mathf.Sin(puzzle.A*21)*puzzle.Speed*2.9f);
                    break;
                case BespokeFinale.Sluice:
                    float difference = .123f * (1-puzzle.B);
                    BespokeProp("Water A").localPosition = P(-.164f,-.211f+difference,-.265f);
                    BespokeProp("Water B").localPosition = P(.164f,-.211f-difference,-.265f);
                    BespokeProp("Float A").localPosition = P(-.239f,-.169f+difference,-.231f);
                    BespokeProp("Float B").localPosition = P(.239f,-.169f-difference,-.231f);
                    BespokePart(4).localRotation *= Quaternion.Euler(puzzle.A * 147,0,0);
                    BespokePart(2).localPosition += Vector3.up * (puzzle.C * .42f);
                    BespokeProp("Boat").localPosition = P(-.19f+.39f*Mathf.SmoothStep(0,1,after),-.17f+difference,-.34f);
                    break;
                case BespokeFinale.Pilot:
                    ShiftBespokeToy(P(.66f-1.47f*puzzle.A,0,puzzle.B*.64f),Quaternion.Euler(0,-puzzle.B*23,0));
                    BespokePart(4).localRotation *= Quaternion.Euler(0,puzzle.B*37,0);
                    BespokePart(3).localRotation *= Quaternion.Euler(puzzle.A*1750,0,0);
                    if(after>0) BespokePart(2).localPosition += Vector3.up*(.15f*Mathf.Sin(after*Mathf.PI));
                    break;
                case BespokeFinale.Balance:
                    Vector3 axle = _workbenchParts[4].RestPosition;
                    Quaternion rotor=Quaternion.Euler(0,0,puzzle.Angle);
                    for (int i=2;i<=5;i++)
                    {
                        Quaternion weight = i==5 ? Quaternion.Euler(0,0,puzzle.A*360) : Quaternion.identity;
                        Transform part=BespokePart(i);
                        part.localPosition=axle+rotor*weight*(_workbenchParts[i].RestPosition-axle);
                        part.localRotation=rotor*weight*_workbenchParts[i].RestRotation;
                    }
                    BespokeProp("Heavy blade brass seam").localPosition=axle+rotor*P(.182f,.323f,-.028f);
                    break;
                case BespokeFinale.Signal:
                    BespokePart(3).Find("Telegraph Lever").localRotation = Quaternion.Euler(0,0,puzzle.Holding ? -18 : 0);
                    BespokeProp("Beacon").gameObject.SetActive(puzzle.Holding || after > 0 && after < .65f);
                    BespokeProp("Reply").gameObject.SetActive(puzzle.Complete && after>.28f);
                    break;
                case BespokeFinale.Grip:
                    Vector3 shoulder = _workbenchParts[5].RestPosition;
                    Vector3 jaw = _workbenchParts[4].RestPosition;
                    Vector3 target = jaw + P(-.37f*puzzle.A,.35f*puzzle.B,.42f*puzzle.A*puzzle.B);
                    Quaternion shoulderTurn = Quaternion.FromToRotation(jaw - shoulder, target - shoulder);
                    BespokePart(5).localRotation = shoulderTurn * _workbenchParts[5].RestRotation;
                    BespokePart(4).localPosition = shoulder + shoulderTurn * (jaw - shoulder);
                    BespokePart(4).localRotation = shoulderTurn * _workbenchParts[4].RestRotation *
                        Quaternion.Euler(puzzle.Holding ? 15 : 0,0,0);
                    Vector3 envelope = P(.386f,-.11f,-.45f);
                    BespokeProp("Letter").localPosition = shoulder + shoulderTurn * (envelope-shoulder) - Vector3.up * (.13f*after);
                    if (puzzle.Complete)
                    {
                        BespokePart(3).localRotation *= Quaternion.Euler(-36*Mathf.Sin(after*Mathf.PI),0,0);
                        if(after>.37f)
                        {
                            BespokeProp("Letter").gameObject.SetActive(false);
                            Vector3 shift=P(.73f*(after-.37f),.037f*Mathf.Abs(Mathf.Sin(after*28)),0);
                            for(int i=0;i<_workbenchParts.Length;i++) BespokePart(i).localPosition += shift;
                        }
                    }
                    break;
                case BespokeFinale.Bolt:
                    BespokeProp("Pin 0").localPosition=P(-.153f,-.04f+(puzzle.FirstPin?.082f:0),-.379f);
                    BespokeProp("Pin 1").localPosition=P(-.041f,-.04f-(puzzle.SecondPin?.082f:0),-.379f);
                    BespokePart(3).localPosition += Vector3.right*(puzzle.A*.16f);
                    BespokeProp("Pantry light").gameObject.SetActive(puzzle.Complete);
                    if(after>0)
                    {
                        Vector3 hinge=_workbenchParts[2].RestPosition;
                        var open=Quaternion.Euler(0,-91*Mathf.SmoothStep(0,1,after),0);
                        BespokePart(2).localRotation=open*_workbenchParts[2].RestRotation;
                        BespokePart(3).localPosition=hinge+open*(BespokePart(3).localPosition-hinge);
                        BespokePart(3).localRotation=open*_workbenchParts[3].RestRotation;
                    }
                    break;
                case BespokeFinale.Water:
                    var tilt=Quaternion.Euler(0,0,-52*puzzle.B);
                    Vector3 pivot=_workbenchParts[2].RestPosition;
                    Vector3 nozzle=_workbenchParts[4].RestPosition-pivot+P(.16f,.085f,-.047f);
                    Vector3 pourAt=P(-.03f+puzzle.A*.43f,-.012f,-.324f)-tilt*nozzle;
                    for(int j=2;j<=4;j++)
                    {
                        BespokePart(j).localPosition=pourAt+tilt*(_workbenchParts[j].RestPosition-pivot);
                        BespokePart(j).localRotation=tilt*_workbenchParts[j].RestRotation;
                    }
                    BespokeProp("Stream").localPosition=BespokePart(4).localPosition+tilt*P(.16f,.085f,-.047f);
                    BespokeProp("Stream").gameObject.SetActive(puzzle.B>.22f && puzzle.Holding);
                    for(int i=0;i<3;i++)
                    {
                        var plant=BespokeProp($"Pot {i}/Plant");
                        plant.localScale=P(1,.52f+.48f*puzzle.Water[i],1);
                        plant.localRotation=Quaternion.Euler(0,0,34*(1-puzzle.Water[i])*(i==1?-1:1));
                    }
                    break;
                case BespokeFinale.Melody:
                    BespokePart(1).localRotation *= Quaternion.Euler(-35-after*42,0,0);
                    BespokePart(6).localRotation *= Quaternion.Euler(puzzle.Angle+puzzle.A*44,0,0);
                    for(int i=0;i<3;i++)
                    for(int j=0;j<3;j++)
                        BespokeProp($"Music sockets/Hole {i} {j}/Pin head").gameObject.SetActive(puzzle.Notes[i]==j);
                    break;
            }
        }

        void ShiftBespokeToy(Vector3 offset, Quaternion turn)
        {
            for(int part=0;part<_workbenchParts.Length;part++)
            {
                var node=BespokePart(part);
                node.localPosition=offset+turn*_workbenchParts[part].RestPosition;
                node.localRotation=turn*_workbenchParts[part].RestRotation;
            }
        }
    }
}
