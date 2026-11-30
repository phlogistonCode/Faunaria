#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    sealed partial class ToyPreviewStage
    {
        public string VerifyBespoke(BespokeAssembly design, int profile, int toy)
        {
            if (!PrepareSpatialAssembly(design.Key, profile))
                throw new InvalidOperationException("Missing rig for " + design.Key);
            int count = design.Parts.Length;
            var poses = new SpatialPartPose[count + 1];
            var orbit = Quaternion.Euler(SocketFacesDown(1) ? 18 : -17, -19, 8);
            var guides = new List<float>();
            for (int i = 1; i <= count; i++)
            {
                if (_model.transform.Find(BespokeAssembly.SocketName(i)) == null)
                    throw new InvalidOperationException($"{design.Key} has no authored socket {i}");
                for (int part = 0; part < poses.Length; part++)
                    poses[part] = new SpatialPartPose(part < i,new Vector2(150,610),Quaternion.identity);
                PoseSpatialAssembly(orbit,poses,i,0,true,false);
                var initial = SocketGuide(i);
                guides.Add(initial.Visible ? initial.Screen.x : 0);
                guides.Add(initial.Visible ? initial.Screen.y : 0);
                var facing = FaceSocket(orbit,i);
                PoseSpatialAssembly(facing,poses,i,0,true,false);
                poses[i] = new SpatialPartPose(false,SocketGuide(i).Screen,Quaternion.identity,true);
                if (!PoseSpatialAssembly(facing,poses,i,i,true,false).Ready)
                    throw new InvalidOperationException($"{design.Key} does not fit its joint {i}");
                PartWorldPose(i,out Vector3 at,out var rotation);
                SlideIntoSocket(i,at,rotation,1);
                if ((BespokePart(i).localPosition-_workbenchParts[i].RestPosition).sqrMagnitude > .0001f)
                    throw new InvalidOperationException($"{design.Key} does not return to its authored assembly pose");
            }
            for(int i=0;i<poses.Length;i++) poses[i]=new SpatialPartPose(true,default,default);
            PoseSpatialAssembly(Quaternion.Euler(design.Finale is BespokeFinale.Pilot or BespokeFinale.Water or BespokeFinale.Melody ? 28 : 8,-9,0),
                poses, count,0,false,false);
            var puzzle = new BespokePuzzle(design.Finale);
            PoseBespokeFinale(puzzle);
            for(int i=1;i<=count;i++)
            {
                var guide=SpatialPartCenter(i);
                guides.Add(guide.x);
                guides.Add(guide.y);
            }
            VerifyPuzzle(puzzle);
            PoseBespokeFinale(puzzle);
            return string.Join(",",guides.ConvertAll(v=>v.ToString("F1",CultureInfo.InvariantCulture)));
        }

        static void VerifyPuzzle(BespokePuzzle puzzle)
        {
            float now = 10;
            void Advance(float seconds)
            {
                int frames = Mathf.CeilToInt(60*seconds);
                for(int i=0;i<frames;i++) { now += 1f/60; puzzle.Tick(now); }
            }
            void Move(int action,float x,float y)
            {
                puzzle.Start(action,now);
                puzzle.Drag(new Vector2(x,y),now);
                puzzle.Release(now);
            }
            switch(puzzle.Kind)
            {
                case BespokeFinale.Optics: Move(0,62.5f,0); break;
                case BespokeFinale.Brake:
                    Move(0,0,0);
                    for(int i=0;i<140 && puzzle.A<.54f;i++) Advance(1f/60);
                    puzzle.Start(0,now);
                    Advance(2.2f);
                    break;
                case BespokeFinale.Sluice:
                    Move(1,0,-110);
                    if (puzzle.Complete) throw new InvalidOperationException("Sluice opened against unequal pressure.");
                    Move(0,100,0); Advance(1.65f); Move(1,0,-110);
                    break;
                case BespokeFinale.Pilot:
                    Move(0,0,26); Advance(1.32f); Move(0,0,-55); Advance(2.6f);
                    break;
                case BespokeFinale.Balance:
                    Move(0,0,0); Move(1,163,0); Move(0,0,0);
                    break;
                case BespokeFinale.Signal:
                    Move(0,0,0);
                    puzzle.Start(0,now); Advance(.55f); puzzle.Release(now);
                    Move(0,0,0);
                    break;
                case BespokeFinale.Grip:
                    Move(0,0,0);
                    if (puzzle.Complete) throw new InvalidOperationException("Crab released a letter outside the bag.");
                    Move(0,-94,-96);
                    break;
                case BespokeFinale.Bolt:
                    Move(2,100,0);
                    if (puzzle.Complete) throw new InvalidOperationException("Deadbolt passed through both pins.");
                    Move(0,0,-35); Move(1,0,35); Move(2,100,0);
                    break;
                case BespokeFinale.Water:
                    for(int i=0;i<3;i++)
                    {
                        puzzle.Start(0,now);
                        puzzle.Drag(new Vector2(i==0?-114:114,52),now);
                        Advance(1.4f);
                        puzzle.Release(now);
                    }
                    break;
                case BespokeFinale.Melody:
                    Move(1,0,0); Move(6,0,0); Move(8,0,0); Move(0,55,0); Advance(1.31f);
                    break;
            }
            if (!puzzle.Complete) throw new InvalidOperationException($"Unfinished finale {puzzle.Kind}. A={puzzle.A:F2}, B={puzzle.B:F2}, C={puzzle.C:F2}, phase={puzzle.Phase}.");
            Advance(.6f);
        }
    }
}
#endif
