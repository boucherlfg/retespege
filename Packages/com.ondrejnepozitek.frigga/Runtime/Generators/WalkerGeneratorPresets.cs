using System;
using System.Collections.Generic;
using UnityEngine;

namespace Frigga
{
    public static class WalkerGeneratorPresets
    {
        public static List<WalkerGeneratorPreset> GetPresets()
        {
            return new List<WalkerGeneratorPreset>()
            {
                new WalkerGeneratorPreset("Dungeon", ApplyDungeonPreset),
                new WalkerGeneratorPreset("Island", ApplyIslandPreset),
            };
        }

        private static void ApplyDungeonPreset(WalkerGenerator generator)
        {
            SetFixedLevelSize(generator, 0.3f);
            
            generator.RotationChance = 0.03f;
            generator.RotateRightWeight = 1;
            generator.RotateLeftWeight = 1;
            generator.RotateBackwardWeight = 0;
            generator.MaxStepsWithoutRotation = 15;

            generator.MaxWalkerCount = 1;
            generator.WalkerSpawnChance = 1;
            generator.WalkerDeathChance = 0;

            generator.SpawnChunkChance = 0.5f;
            generator.Spawn2x2ChunkWeight = 1;
            generator.Spawn3x3ChunkWeight = 1;
        }
        
        private static void ApplyIslandPreset(WalkerGenerator generator)
        {
            SetDynamicLevelSize(generator);
            
            generator.RotationChance = 1;
            generator.RotateRightWeight = 1;
            generator.RotateLeftWeight = 1;
            generator.RotateBackwardWeight = 1;
            generator.MaxStepsWithoutRotation = 10;

            generator.MaxWalkerCount = 10;
            generator.WalkerSpawnChance = 1;
            generator.WalkerDeathChance = 0.2f;

            generator.SpawnChunkChance = 0.2f;
            generator.Spawn2x2ChunkWeight = 5;
            generator.Spawn3x3ChunkWeight = 1;
        }

        private static void SetFixedLevelSize(WalkerGenerator generator, float fillRatio)
        {
            if (!generator.FixedLevelSize)
            {
                var targetFloorTileCount = generator.TargetTileCount;
                var targetTotalTileCount = targetFloorTileCount / fillRatio;
                var size = (int)Math.Sqrt(targetTotalTileCount);
                generator.LevelSize = new Vector2Int(size, size);
            }
            
            generator.FillRatio = fillRatio;
            generator.FixedLevelSize = true;
        }
        
        private static void SetDynamicLevelSize(WalkerGenerator generator)
        {
            if (generator.FixedLevelSize)
            {
                var targetFloorTileCount = generator.LevelSize.x * generator.LevelSize.y * generator.FillRatio;
                generator.TargetTileCount = (int) targetFloorTileCount;
            }
            
            generator.FixedLevelSize = false;
        }
    }

    public class WalkerGeneratorPreset
    {
        public string Name { get; }
        
        public Action<WalkerGenerator> Action { get; }
        
        public WalkerGeneratorPreset(string name, Action<WalkerGenerator> action)
        {
            Name = name;
            Action = action;
        }
    }
}