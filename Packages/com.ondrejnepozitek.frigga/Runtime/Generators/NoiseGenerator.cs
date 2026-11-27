using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;

namespace Frigga
{
    /// <summary>
    /// This is the main class for generating levels based on noise.
    /// The idea is that we configure one or more noises which are then evaluated for each position in the level
    /// and mapped to different tiles and biomes.
    /// </summary>
    public class NoiseGenerator : GeneratorBase, INoiseProvider
    {
        public NoisesConfig Noises = new NoisesConfig()
        {
            Configs = new List<NoiseConfig>()
            {
                new NoiseConfig()
                {
                    Id = 1,
                    Name = "Terrain",
                }
            }
        };

        public NoiseMappingConfig NoiseMapping = new NoiseMappingConfig();
        public BiomesConfig Biomes = new BiomesConfig();
        public StructuresConfig Structures = new StructuresConfig();
        public ChunkSizesConfig ChunkSizes = new ChunkSizesConfig();
        public ConnectivityConfig Connectivity = new ConnectivityConfig();
        public BorderConfig Border = new BorderConfig();
        public Vector2Int LevelSize = new Vector2Int(75, 75);
        [FormerlySerializedAs("CenterLevel")]
        public bool CenterGrid;

        NoisesConfig INoiseProvider.Noises => Noises;
        NoiseMappingConfig INoiseProvider.NoiseMapping => NoiseMapping;

        private StructureSpawnerResult _structuresResult;

        protected override void InitializePostProcessors()
        {
            // Do not register callbacks now as we need to register internal callbacks first
            foreach (var postProcessor in GetTypedPostProcessors<NoiseGeneratorPostProcessor>(false))
            {
                postProcessor.Initialize(this, GeneratorResult);
            }
        }

        protected override IEnumerable<GeneratorProgress> GenerateLayout(GeneratorResult result)
        {
            var intGrid = new IntGrid();
            result.IntGrid = intGrid;
            result.Bounds = new BoundsInt(Vector3Int.zero, new Vector3Int(LevelSize.x, LevelSize.y, 1));
            result.GlobalBiomes = Biomes.GlobalBiomes;
            
            var expectedCapacity = 1.1 * (result.Bounds.size.x + 2 * Border.Size) * (result.Bounds.size.y + 2 * Border.Size);
            intGrid.EnsureCapacity((int) expectedCapacity);

            var defaultNoiseEvaluator = new NoiseEvaluator(new NoiseEvaluatorConfig()
            {
                Noises = Noises.Configs,
                Bounds = result.Bounds,
                Seed = result.Seed,
            });
            var compositeNoiseEvaluator = new CompositeNoiseEvaluator(defaultNoiseEvaluator);            

            // Collect post-processors
            var hasPostProcessors = PostProcessors.Length != 0 || (OnLevelGenerated != null && OnLevelGenerated.GetPersistentEventCount() != 0);
            
            // Register built-in callbacks
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.Border, HandleBorder);
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.NoiseMapping, (r) => HandleNoiseMapping(r, compositeNoiseEvaluator));
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.NoiseMapping + 1, (r) => DoCenterGrid(r, hasPostProcessors));
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.Connectivity, HandleConnectivity);
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.Structures, HandleStructures);
            Callbacks.RegisterCoroutine(NoiseGeneratorPostProcessor.ExecutionOrder.ChunkSizes, HandleChunkSizes);

            // Setup noise evaluator for post-processors with the correct type
            foreach (var postProcessor in GetTypedPostProcessors<NoiseGeneratorPostProcessor>(false))
            {
                postProcessor.SetupNoiseEvaluators(compositeNoiseEvaluator);
            }

            // Setup callbacks in all post-processors
            foreach (var postProcessor in PostProcessors)
            {
                postProcessor.SetupCallbacks(Callbacks);
            }

            // Run callbacks until the ChunkSizes step
            foreach (var _ in Callbacks.RunUntil(NoiseGeneratorPostProcessor.ExecutionOrder.ChunkSizes, result))
            {
                yield return null;
            }
        }

        private IEnumerator HandleBorder(GeneratorResult result)
        {
            if (Border != null && Border.Enabled && Border.Size > 0)
            {
                result.Bounds = new BoundsInt(
                    result.Bounds.position - new Vector3Int(Border.Size, Border.Size),
                    result.Bounds.size + 2 * new Vector3Int(Border.Size, Border.Size)
                );

                var borderTileData = new IntGrid.TileData();
                borderTileData.Tile = Border.Tile; // TODO: value or tile?
                borderTileData.Biomes = new BiomesSelection();
                if (Border.Biome > 0)
                {
                    borderTileData.Biomes.SetBiomeSelected(Border.Biome, true);
                }

                for (int i = 0; i < Border.Size; i++)
                {
                    for (int j = 0; j < result.Bounds.size.y; j++)
                    {
                        result.IntGrid.SetTileData(result.Bounds.position + new Vector3Int(i, j, 0), borderTileData);
                        result.IntGrid.SetTileData(result.Bounds.max - new Vector3Int(i + 1, j + 1, 1), borderTileData);
                    }

                    for (int j = Border.Size; j < result.Bounds.size.x - Border.Size; j++)
                    {
                        result.IntGrid.SetTileData(result.Bounds.position + new Vector3Int(j, i, 0), borderTileData);
                        result.IntGrid.SetTileData(result.Bounds.position + new Vector3Int(j, i + result.Bounds.size.y - Border.Size, 0), borderTileData);
                    }

                    yield return null;
                }
            }
        }

        private IEnumerator HandleNoiseMapping(GeneratorResult result, INoiseEvaluator noiseEvaluator)
        {
            var noiseMappingEvaluator = new NoiseMappingEvaluator(new NoiseMappingEvaluatorConfig()
            {
                IntGrid = result.IntGrid,
                Bounds = result.Bounds,
                MappingConfig = NoiseMapping,
                NoiseEvaluator = noiseEvaluator,
            });

            noiseMappingEvaluator.Run();
            yield break;
        }

        private IEnumerator HandleConnectivity(GeneratorResult result)
        {
            if (Connectivity.WalkableTiles != null && Connectivity.Enabled)
            {
                var connectivityPostProcessorConfig = new ConnectivityPostProcessorConfig()
                {
                    Bounds = result.Bounds,
                    Seed = result.Seed,
                    ConnectivityConfig = Connectivity,
                    IntGrid = result.IntGrid,
                };
                var connectivityPostProcessor = new ConnectivityPostProcessor(connectivityPostProcessorConfig);
                var connectivityEnumerator = connectivityPostProcessor.Run();
                while (connectivityEnumerator.MoveNext())
                {
                    yield return null;
                }
            }
        }

        private IEnumerator HandleStructures(GeneratorResult result)
        {
            if (!Structures.Enabled)
            {
                yield break;
            }

            var structuresSpawnerConfig = new StructuresSpawnerConfig()
            {
                IntGrid = result.IntGrid,
                Seed = result.Seed,
                ObjectsContainer = result.ObjectsContainer,
                StructuresConfig = Structures,
                OutputTilemaps = result.ThemeTilemaps,
            };
            var structuresSpawner = new StructuresSpawner(structuresSpawnerConfig);

            var enumerator = structuresSpawner.RunWithEnumerator();
            while (enumerator.MoveNext())
            {
                yield return null;
            }

            var structuresResult = enumerator.Result;

            result.Structures = structuresResult.StructureInstances;
            result.FixedPositions ??= new List<Vector3Int>();
            foreach (var structure in result.Structures)
            {
                result.FixedPositions.AddRange(structure.FixedPositions);
            }

            _structuresResult = structuresResult;
        }

        private IEnumerator HandleChunkSizes(GeneratorResult result)
        {
            if (ChunkSizes != null && ChunkSizes.Enabled && ChunkSizes.Items != null)
            {
                var fixedPositions = _structuresResult?.UsedPositions ?? result.FixedPositions?.ToHashSet();
                foreach (var chunkSizeConfig in ChunkSizes.Items)
                {
                    var postProcessor = new ChunkSizePostProcessor(new ChunkSizePostProcessorConfig()
                    {
                        Bounds = result.Bounds,
                        IntGrid = result.IntGrid,
                        FixedTiles = fixedPositions,
                        TargetTile = chunkSizeConfig.TargetTile,
                        MinimumChunkSize = chunkSizeConfig.MinimumSize,
                        FallbackTile = chunkSizeConfig.FallbackTile > 0 ? chunkSizeConfig.FallbackTile : null,
                        EnforceStrongConstraint = true,
                        EnforceWeakConstraint = true,
                    });
                    var postProcessorEnumerator = postProcessor.RunWithEnumerator();
                    while (postProcessorEnumerator.MoveNext())
                    {
                        yield return null;
                    }
                }
            }
        }

        private IEnumerator DoCenterGrid(GeneratorResult result, bool hasPostProcessors)
        {
            if (CenterGrid)
            {
                if (hasPostProcessors)
                {
                    Debug.LogWarning(
                        $"If you're placing objects in the scene, it's recommended to disable Center Grid to prevent issues with objects being offset when using post-processors."
                    );
                }
                
                var center = result.Bounds.min + (result.Bounds.max - result.Bounds.min) / 2;
                var layoutGrid = result.IntGridTilemap.layoutGrid;
                var transformedCenter = layoutGrid.GetCellCenterWorld(-new Vector3Int(center.x, center.y));
                transformedCenter.z = 0;
                result.RootGameObject.transform.position = transformedCenter;
            }

            yield break;
        }

        protected override List<string> ValidateConfiguration()
        {
            return new List<string>();
        }
    }
}