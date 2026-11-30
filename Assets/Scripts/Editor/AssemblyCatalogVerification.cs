using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.Editor
{
    public static class AssemblyCatalogVerification
    {
        public static void Run()
        {
            Type stageType = Type.GetType("Faunaria.UI.ToyPreviewStage, Assembly-CSharp", true);
            using var stage = (IDisposable)Activator.CreateInstance(stageType, true);
            var geometry = stageType.GetMethod("CheckCatalogGeometry");
            var bespokeGeometry = stageType.GetMethod("VerifyBespoke");
            var guides = new List<string>();
            var bespokeGuides = new List<string>();
            var actions = new HashSet<string>();
            int variants = 0;
            for (int id = 0; id < EggAlbum.Toys.Length; id++)
            {
                var toy = EggAlbum.Toys[id];
                string key = toy.ModelKey;
                bool wireBug = ToyAssembly.IsWireBug(id);
                bool described = ToyAssembly.TryMechanism(id, out var mechanism);
                if (!wireBug && !described) throw new InvalidOperationException("Recipe missing for " + key);
                if (described && !actions.Add(mechanism.Instruction))
                    throw new InvalidOperationException("Duplicate instruction: " + mechanism.Instruction);
                if (Resources.Load<Texture2D>("Sunny/Assembly/Parts/" + key) == null ||
                    Resources.Load<TextAsset>("Sunny/Assembly/Parts/" + key) == null)
                    throw new InvalidOperationException("Instructions or capsule art missing for " + key);
                foreach (bool ultra in toy.HasUltra ? new[] { false, true } : new[] { false })
                {
                    var fixture = new EggProgress
                    {
                        CampaignVersion = 2, EconomyVersion = 1, AlbumVersion = 2, EggChainMigrated = true,
                        AssemblyRecipeVersion = ToyAssembly.RecipeVersion,
                        PendingToy = id, PendingEggType = EggAlbum.ForToy(toy).EggType,
                        PendingNew = !ultra, PendingUltra = ultra, PendingUnwrapStage = UnwrapStage.Assembly,
                        Found = { id }
                    };
                    var game = new EggGame(fixture);
                    int count = ToyAssembly.StepsFor(id, ultra);
                    for (int i = 0; i < count; i++)
                    {
                        var step = ToyAssembly.StepFor(id, ultra, i);
                        if (game.AssemblePart(AssemblyMotion.Paint) || !game.AssemblePart(step.Motion))
                            throw new InvalidOperationException($"Invalid assembly transition for {key} at {i}.");
                        if (i == 0 && new EggGame(fixture).Progress.PendingUnwrapProgress != 1)
                            throw new InvalidOperationException("Progress is lost for " + key);
                    }
                    if (game.Unwrapping != UnwrapStage.Reward)
                        throw new InvalidOperationException("Reward unavailable for " + key);
                    variants++;
                }
                if (BespokeAssembly.For(key) is { } design)
                {
                    string points = (string)bespokeGeometry.Invoke(stage, new object[] { design, ToyAssembly.SpatialProfile(toy), id });
                    bespokeGuides.Add($"{key},{id},{points}");
                    continue;
                }
                if (!described) continue;
                int first = ToyAssembly.StepFor(id, false, 0).Part;
                string guide = (string)geometry.Invoke(stage, new object[] { key, ToyAssembly.SpatialProfile(toy), first, id });
                guides.Add($"{key},{id},{first},{mechanism.Operation},{guide}");
            }
            File.WriteAllLines(Path.Combine(Path.GetTempPath(), "collectorria-catalog-guides.csv"), guides);
            File.WriteAllLines(Path.Combine(Path.GetTempPath(), "collectorria-bespoke-guides.csv"), bespokeGuides);
            Debug.Log($"COLLECTORRIA_CATALOG_VERIFIED {EggAlbum.Toys.Length} toys / {variants} recipes / {guides.Count * 2} sockets");
            Debug.Log($"COLLECTORRIA_BESPOKE_VERIFIED {bespokeGuides.Count} playable finales");
            VerifyThirdCollection();
        }

        static void VerifyThirdCollection()
        {
            var saved = new EggProgress
            {
                CampaignVersion = 2, EconomyVersion = 1, AlbumVersion = 2, EggChainMigrated = true,
                Coins = 20, Stock = 4, TutorialMergedEgg = true
            };
            saved.Found.AddRange(EggAlbum.TutorialSeries[0].Toys);
            var early = new EggGame(saved);
            if (early.IsSeriesUnlocked(2) || early.UpgradeDiscovered(WorkshopUpgrade.BowlFour))
                throw new InvalidOperationException("Third collection is open before finishing the second.");
            saved.Found.AddRange(EggAlbum.TutorialSeries[1].Toys);
            // An existing campaign can earn these collections without upgrades or a paid shift.
            var game = new EggGame(saved);
            bool chain = game.WorkshopUnlocked && game.IsSeriesUnlocked(2) &&
                game.BuyUpgrade(WorkshopUpgrade.Gear) && game.BuyUpgrade(WorkshopUpgrade.PairClamp) &&
                game.BuyUpgrade(WorkshopUpgrade.BowlFour) && game.BasketCapacity == 4 &&
                game.DropBasketEgg() && game.DropBasketEgg() && game.MergeBasketEggs(0, 1) &&
                game.DropBasketEgg() && game.DropBasketEgg() && game.MergeBasketEggs(1, 2) &&
                game.MergeBasketEggs(0, 1);
            if (!chain || !saved.Basket.SequenceEqual(new[] { 3 }) || !game.OpenBasketEgg(0) ||
                EggGame.SeriesOf(saved.PendingToy) != 2)
                throw new InvalidOperationException("Campaign cannot produce and open a third-grade egg.");
            Debug.Log("COLLECTORRIA_THIRD_SERIES_VERIFIED grade 1 -> 2 -> 3");
        }

        public static void VerifyAndBuild()
        {
            Run();
            global::ChocolateEggBuild.Run();
        }
    }
}
