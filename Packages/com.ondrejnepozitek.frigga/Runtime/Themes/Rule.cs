using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Frigga
{
    /// <summary>
    /// Represents a single rule in a theme.
    /// </summary>
    [Serializable]
    public class Rule
    {
        public int Id => _id;
        
        /// <summary>
        /// Unique ID of the rule, should not be modified.
        /// </summary>
        [SerializeField]
        private int _id;
        
        /// <summary>
        /// Whether the rule is enabled or not.
        /// Disabled rules are not used when the theme is applied.
        /// </summary>
        public bool IsEnabled = true; 
        
        /// <summary>
        /// Pattern that describes the values of neighboring tiles that need to be satisfied to use the rule.
        /// 
        /// The length of the list should always be the second power of an integer,
        /// denoting a k by k square of neighboring tiles.
        ///
        /// For example, for a 3 by 3 pattern like this:
        /// 0 1 0
        /// 0 1 1
        /// 1 0 1
        ///
        /// the neighbor offsets are:
        /// (-1,  1) (0,  1) (1,  1)
        /// (-1,  0) (0,  0) (1,  0)
        /// (-1, -1) (0, -1) (1, -1)
        ///
        /// the Pattern list would be:
        /// [0, 1, 0, 0, 1, 1, 1, 0, 1]
        /// (left to right, top to bottom)
        ///
        /// This field should not be modified directly.
        /// </summary>
        public List<int> Pattern;
        
        /// <summary>
        /// Specifies the type of output of the rule.
        /// Possible values are Tile, GameObject and it is also planned to support multiple tiles as a single output.
        /// </summary>
        // TODO: should we allow mixing different output types in a single rule?
        public RuleOutput OutputType;

        /// <summary>
        /// List of tiles that are used as the rule output if OutputType is set to Tile.
        /// </summary>
        public List<TileOutput> Tiles = new List<TileOutput>();
        
        /// <summary>
        /// List of game objects that are used as the rule output if OutputType is set to GameObject.
        /// </summary>
        public List<GameObjectOutput> GameObjects = new List<GameObjectOutput>();
        
        /// <summary>
        /// List of multi-tile outputs that are used as the rule output if OutputType is set to MultiTile.
        /// </summary>
        public List<MultiTileOutput> MultiTiles = new List<MultiTileOutput>();

        /// <summary>
        /// Probability that a rule will be applied.
        /// Should be an integer between 1 and 100 (inclusive);
        /// </summary>
        [Range(1, 100)] 
        public int Probability = 100;

        /// <summary>
        /// Size of the pattern.
        /// PatternSize is equal to k if the pattern is of size k by k.
        /// </summary>
        public int PatternSize => (int)Math.Sqrt(Pattern.Count);

        /// <summary>
        /// Whether the pattern (and the output) can be reflected over the X axis.
        /// </summary>
        public bool MirrorX;
        
        /// <summary>
        /// Whether the pattern (and the output) can be reflected over the Y axis.
        /// </summary>
        public bool MirrorY;
        
        /// <summary>
        /// Whether the pattern (and the output) can be rotated by multiples of 90 degrees.
        /// </summary>
        public bool Rotate;
        
        /// <summary>
        /// When enabled, the output will not rotate/reflect together with the pattern.
        /// This is useful for 2D tiles when it might be useful to transform the pattern while keeping the tile intact.
        /// </summary>
        public bool LockTransform;
        
        /// <summary>
        /// Configures whether the rules should be applied only on every n-th tile.
        /// <see cref="ModuloOptions"/>
        /// </summary>
        public ModuloOptions Modulo = new ModuloOptions();
        
        /// <summary>
        /// Configures how the rule output should be transformed with respect to position and rotation.
        /// <see cref="TransformOptions"/>
        /// </summary>
        public TransformOptions Transform = new TransformOptions();
        
        /// <summary>
        /// Configures whether/how perlin noise should be applied to the rule.
        /// </summary>
        public PerlinOptions Perlin = new PerlinOptions();
        
        /// <summary>
        /// Configures whether/how perlin noise should be applied to the rule.
        /// </summary>
        public BlueNoiseOptions BlueNoise = new BlueNoiseOptions();

        /// <summary>
        /// Anchor of the rule in case multi-tile outputs are used.
        /// The default anchor is the center anchor.
        /// </summary>
        public Vector3Int Anchor = new Vector3Int(0, 0);

        /// <summary>
        /// Specifies which elements of the grid this rule occupies.
        /// This is important when deciding if another rule can be placed at that part of the grid or not.
        ///
        /// For 2D tiles the GridElementType.Cell is the most important as that just means that the tile occupies the inside of a single grid cell.
        /// For 3D levels when using game objects, it is useful being able to specify that a rule covers a cell edge or corner.
        /// For example, if we have thin walls that are placed on the border of two grid cells, we want to specify that the rule only covers that single edge.
        /// </summary>
        // TODO(v1): Remove FormerlySerializedAs
        // TODO: replace later with the new element type
        [FormerlySerializedAs("RulePlacements")] 
        public List<GridElementEnumeration> RulePlacement = new List<GridElementEnumeration>()
        {
            GridElementEnumeration.Cell,
        };
        
        public Rule(int id)
        {
            _id = id;
            Pattern = new List<int>() { 0, 0, 0, 0, 0, 0, 0, 0, 0 };
            Perlin.Seed = Random.Range(int.MinValue, int.MaxValue);
            BlueNoise.Seed = Random.Range(0, 64);
        }

        /// <summary>
        /// Duplicates the provided rule, changing only the id.
        /// </summary>
        /// <param name="otherRule"></param>
        /// <param name="theme"></param>
        /// <returns></returns>
        public static Rule CreateFrom(Rule otherRule, Theme theme)
        {
            // TODO(v1): make sure nothing is missing here, make it part of release process
            return new Rule(theme.GetNextId())
            {
                Modulo = new ModuloOptions()
                {
                    ModuloX = otherRule.Modulo.ModuloX,
                    ModuloY = otherRule.Modulo.ModuloY,
                    OffsetX = otherRule.Modulo.OffsetX,
                    OffsetY = otherRule.Modulo.OffsetY,
                },
                Transform = new TransformOptions()
                {
                    Offset = otherRule.Transform.Offset,
                    Rotation = otherRule.Transform.Rotation,
                },
                Perlin = new PerlinOptions()
                {
                  Enabled = otherRule.Perlin.Enabled,
                  Scale = otherRule.Perlin.Scale,
                  Seed = otherRule.Perlin.Seed,
                  Threshold = otherRule.Perlin.Threshold,
                },
                BlueNoise = new BlueNoiseOptions()
                {
                    Enabled = otherRule.BlueNoise.Enabled,
                    Seed = otherRule.BlueNoise.Seed,
                    Distance = otherRule.BlueNoise.Distance,
                },
                IsEnabled = otherRule.IsEnabled,
                OutputType = otherRule.OutputType,
                RulePlacement = otherRule.RulePlacement.ToList(),
                Pattern = otherRule.Pattern.ToList(),
                Rotate = otherRule.Rotate,
                Probability = otherRule.Probability,
                MirrorX = otherRule.MirrorX,
                MirrorY = otherRule.MirrorY,
                LockTransform = otherRule.LockTransform,
                Anchor = otherRule.Anchor,
                Tiles = otherRule.Tiles.Select(x => new TileOutput()
                {
                    Tile = x.Tile,
                }).ToList(),
                GameObjects = otherRule.GameObjects.Select(x => new GameObjectOutput()
                {
                    GameObject = x.GameObject,
                    Size = x.Size,
                }).ToList(),
                MultiTiles = otherRule.MultiTiles.Select(x => new MultiTileOutput()
                {
                    Tiles = x.Tiles.ToArray(),
                    Size = x.Size
                }).ToList(),
            };
        }

        /// <summary>
        /// Transforms rule placements to a list of grid objects which are just a different representation of the same concept.
        /// </summary>
        public List<GridElement> GetGridElements(Vector3Int size, Vector3Int offset)
        {
            var gridElements = new List<GridElement>();

            for (int i = 0; i < size.x; i++)
            {
                for (int j = 0; j < size.y; j++)
                {
                    var position = new Vector3Int(i, j) + offset;
                    foreach (var gridElementType in RulePlacement)
                    {
                        var gridElement = GetGridElement(gridElementType);
                        gridElement = gridElement.Move(position);
                        gridElements.Add(gridElement);
                    }
                    
                    // If we have a size larger than (1,1), we always need to add the Cell element
                    // See ThemeLayerData._multiTileCellToOriginPosition
                    if (size.x > 1 || size.y > 1)
                    {
                        var gridElement = GetGridElement(GridElementEnumeration.Cell);
                        gridElement = gridElement.Move(position);
                        gridElements.Add(gridElement);
                    }
                }
            }

            // If we have multi-tile rules, there might be overlap in grid elements
            if (size.x > 1 || size.y > 1)
            {
                gridElements = gridElements.Distinct().ToList();
            }
            
            return gridElements;
        }

        private GridElement GetGridElement(GridElementEnumeration gridElementType)
        {
            switch (gridElementType)
            {
                case GridElementEnumeration.Cell:
                    return new GridElement(GridElementType.Cell, new Vector3Int(0, 0, 0), new Vector3Int(0, 0, 0));
                case GridElementEnumeration.EdgeLeft:
                    return new GridElement(GridElementType.Edge, new Vector3Int(-1, 0), new Vector3Int(0, 0));
                case GridElementEnumeration.EdgeRight:
                    return new GridElement(GridElementType.Edge, new Vector3Int(0, 0), new Vector3Int(1, 0));
                case GridElementEnumeration.EdgeTop:
                    return new GridElement(GridElementType.Edge, new Vector3Int(0, 0), new Vector3Int(0, 1));
                case GridElementEnumeration.EdgeBottom:
                    return new GridElement(GridElementType.Edge, new Vector3Int(0, 0), new Vector3Int(0, -1));
                case GridElementEnumeration.CornerBottomLeft:
                    return new GridElement(GridElementType.Corner, new Vector3Int(-1, -1), new Vector3Int(0, 0));
                case GridElementEnumeration.CornerTopLeft:
                    return new GridElement(GridElementType.Corner, new Vector3Int(-1, 0), new Vector3Int(0, 1));
                case GridElementEnumeration.CornerTopRight:
                    return new GridElement(GridElementType.Corner, new Vector3Int(0, 0), new Vector3Int(1, 1));
                case GridElementEnumeration.CornerBottomRight:
                    return new GridElement(GridElementType.Corner, new Vector3Int(0, -1), new Vector3Int(1, 0));
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        
        /// <summary>
        /// Sets a single pattern cell of the rule.
        /// Automatically handles resizing the pattern.
        /// </summary>
        /// <param name="position">Position of the cell</param>
        /// <param name="value">Value of the cell, 0 means no value - delete the cell</param>
        public void SetPatternCell(Vector2Int position, int value)
        {
            var cells = GetPatternCells()
                .Where(x => x.Position != position)
                .ToList();
            cells.Add(new PatternCell(position, value));
            UpdatePattern(cells);
        }
        
        /// <summary>
        /// Gets pattern cells of the rule. This is the preferred way of reading the pattern.
        /// </summary>
        /// <returns></returns>
        public IEnumerable<PatternCell> GetPatternCells()
        {
            for (int i = 0; i < Pattern.Count; i++)
            {
                var value = Pattern[i];
                var position = GetPositionFromIndex(i, PatternSize);

                if (value == 0)
                {
                    continue;
                }

                yield return new PatternCell(position, value);
            }
        }
        
        /// <summary>
        /// Computes all rule variants for the rule.
        /// It goes through all the available transformations of the rule pattern and produce a rule variant
        /// for each unique pattern that can be obtained with the transformations.
        /// </summary>
        /// <returns></returns>
        public List<RuleVariant> GetRuleVariants(RuleGroupBiomes biomes)
        {
            var transformations = GetTransformations();
            var variants = new List<RuleVariant>();
            var originalPatternCells = GetPatternCells().ToList();
            var sizes = GetOutputSizes();
            
            foreach (var transformation in transformations)
            {
                foreach (var size in sizes)
                {
                    var anchorOffset = GetAnchorOffset(size);
                    var transformedPatternCells = TransformPattern(originalPatternCells, transformation);
                    var transformedRulePlacement = TransformRulePlacement(
                        LockTransform ? PatternTransformation.Identity :  transformation,
                        size,
                        anchorOffset
                    );
                    
                    // TODO: the toHashSet() is probably not ideal here
                    var existingVariant = variants.FirstOrDefault(x => 
                        x.PatternCells.SequenceEqual(transformedPatternCells)
                        && x.RulePlacement.ToHashSet().SetEquals(transformedRulePlacement)
                    );

                    if (existingVariant == null)
                    {
                        existingVariant = new RuleVariant()
                        {
                            Rule = this,
                            PatternCells = transformedPatternCells,
                            PatternTransformations = new List<PatternTransformation>(),
                            RulePlacement = transformedRulePlacement.ToList(),
                            Biomes = biomes,
                            RuleSize = size,
                        };
                        variants.Add(existingVariant);
                    }

                    // We need special treatment here if LockTransform is enabled
                    // In that case, we only use the identity pattern transformation no matter what was actually applied
                    // TODO: This can lead to issues in the future if we decided to use the PatternTransformations field for other purposes!
                    if (LockTransform)
                    {
                        if (existingVariant.PatternTransformations.Count == 0)
                        {
                            existingVariant.PatternTransformations.Add(PatternTransformation.Identity);
                        }
                    }
                    else
                    {
                        existingVariant.PatternTransformations.Add(transformation);
                    }
                }
            }

            return variants;
        }

        private List<Vector3Int> GetOutputSizes()
        {
            var sizes = new List<Vector3Int>();
            
            switch (OutputType)
            {
                case RuleOutput.MultiTile:
                {
                    foreach (var multiTile in MultiTiles)
                    {
                        sizes.Add(multiTile.Size);
                    }

                    break;
                }
                case RuleOutput.GameObject:
                {
                    foreach (var gameObject in GameObjects)
                    {
                        sizes.Add(gameObject.Size);
                    }

                    break;
                }
                case RuleOutput.Tile:
                    sizes.Add(new Vector3Int(1, 1));
                    break;
                
                default:
                    throw new ArgumentOutOfRangeException(nameof(OutputType));
            }

            return sizes
                .Where(x => x.x > 0 && x.y > 0)
                .Distinct()
                .ToList();
        }

        public bool HasOutput()
        {
            switch (OutputType)
            {
                case RuleOutput.Tile:
                    return Tiles.Count != 0;
                case RuleOutput.GameObject:
                    return GameObjects.Count != 0;
                case RuleOutput.MultiTile:
                    return MultiTiles.Count != 0;
                default:
                    throw new ArgumentOutOfRangeException(nameof(OutputType));
            }
        }
        
        private static Vector2Int GetPositionFromIndex(int index, int size)
        {
            var halfSize = (size - 1) / 2;
            var row = index / size;
            var col = index % size;

            var x = col - halfSize;
            var y = row - halfSize;

            return new Vector2Int(x, y);
        }

        private void UpdatePattern(IReadOnlyCollection<PatternCell> cells)
        {
            var nonZeroCells = cells.Where(x => x.Value != 0).ToList();

            var newSize = 3;
            
            if (nonZeroCells.Count > 0)
            {
                var maxAbsPosition = nonZeroCells
                    .Select(x => x.Position)
                    .Select(x => Math.Max(Math.Abs(x.x), Math.Abs(x.y)))
                    .Max();
                
                newSize = maxAbsPosition * 2 + 1;
                newSize = Math.Max(newSize, 3);
            }
            
            var pattern = new List<int>();
            for (int i = 0; i < newSize * newSize; i++)
            {
                var position = GetPositionFromIndex(i, newSize);
                var value = nonZeroCells.FirstOrDefault(x => x.Position == position)?.Value ?? 0;
                pattern.Add(value);
            }

            Pattern = pattern;
        }

        /// <summary>
        /// Compute the offset of the rule pattern based on the anchor and the size of the rule.
        /// The default value for the anchor is (-1, -1, 0) which means that the anchor is in the bottom left corner of the rule and the offset is (0, 0, 0).
        /// If the anchor is (0, 0, 0), we need to find the center of the rule based on its size and return the offset to that center. (rounding down if the size is even)
        /// If the anchor is (1, 1, 0), we need to find the top right corner of the rule and return the offset to that corner.
        /// For example:
        /// - if rule size is (4, 4, 0) and anchor (1, 1, 0), then offset needs to be (-3, -3, 0) so that the top right corner is at (0, 0, 0).
        /// - if rule size is (3, 5, 0) and anchor (0, 0, 0), then offset needs to be (-1, -2, 0) so that the center is at (0, 0, 0).
        /// - etc.
        /// Similar logic is used for the remaining 6 anchor positions.
        /// </summary>
        /// <param name="size"></param>
        /// <returns></returns>
        public Vector3Int GetAnchorOffset(Vector3Int size) 
        {
            if (size.x == 1 && size.y == 1)
            {
                return new Vector3Int(0, 0, 0);
            }
            
            var offsetX = 0;
            var offsetY = 0;

            if (Anchor.x == -1)
            {
                offsetX = 0;
            }
            else if (Anchor.x == 0)
            {
                offsetX = -(size.x - 1) / 2;
            }
            else if (Anchor.x == 1)
            {
                offsetX = -(size.x - 1);
            }

            if (Anchor.y == -1)
            {
                offsetY = 0;
            }
            else if (Anchor.y == 0)
            {
                offsetY = -(size.y - 1) / 2;
            }
            else if (Anchor.y == 1)
            {
                offsetY = -(size.y - 1);
            }

            return new Vector3Int(offsetX, offsetY, 0);
        }
        
        /// <summary>
        /// The anchor should match the origin of the game object. E.g. when anchor is set to (1,1), the origin of the game object should be in the top right corner.
        /// For the theme runner code, offset of (0,0,0) means that the center of the object is placed at the center of the cell.
        /// When size (1,1) and anchor (0,0), the offset is (0, 0, 0).
        /// When size (1,1) and anchor (-1, -1), that means that the user placed the origin in the bottom left corner of the game object, so the offset should be (-0.5, -0.5, 0) so that the origin matches with the anchor.
        /// When size (2,2) and anchor (0,0), we want the center of the object to be placed at the center of the center cell, so the offset should be (0, 0, 0).
        /// When size (2,2) and anchor (-1, -1), we want the bottom left corner of the object to be placed in the bottom left corner of the cell, so the offset should be (-0.5, -0.5, 0).
        /// </summary>
        /// <param name="size"></param>
        /// <returns></returns>
        public Vector3 GetAnchorOffsetFloat(Vector3Int size) 
        {
            var offsetX = 0f;
            var offsetY = 0f;

            if (Anchor.x == -1)
            {
                offsetX = -0.5f * (size.x - 1);
            }
            else if (Anchor.x == 0)
            {
                offsetX = 0f;
            }
            else if (Anchor.x == 1)
            {
                offsetX = 0.5f * (size.x - 1);
            }

            if (Anchor.y == -1)
            {
                offsetY = -0.5f * (size.y - 1);
            }
            else if (Anchor.y == 0)
            {
                offsetY = 0f;
            }
            else if (Anchor.y == 1)
            {
                offsetY = 0.5f * (size.y - 1);
            }

            return new Vector3(offsetX, offsetY, 0f);
        }
        
        private List<PatternCell> TransformPattern(List<PatternCell> patternCells, PatternTransformation transformation)
        {
            var matrix = transformation.GetMatrix();
            var result = new List<PatternCell>();

            foreach (var patternCell in patternCells)
            {
                var position = matrix.MultiplyPoint(new Vector3(patternCell.Position.x, patternCell.Position.y));
                var positionInt = new Vector2Int((int) Math.Round(position.x), (int) Math.Round(position.y));
                result.Add(new PatternCell(positionInt, patternCell.Value));
            }

            return result.OrderBy(x => x.Position.x).ThenBy(x => x.Position.y).ToList();  
        }
        
        private HashSet<GridElement> TransformRulePlacement(PatternTransformation transformation, Vector3Int size, Vector3Int offset)
        {
            return GetGridElements(size, offset)
                .Select(x => x.TransformAroundOrigin(transformation))
                .ToHashSet();
        }

        private List<PatternTransformation> GetTransformations()
        {
            // Nothing => Identity
            // ReflectX => ReflectX
            // ReflectY => ReflectY
            // ReflectX + ReflectY => ReflectX, ReflectY
            // Rotate => Rotations
            // ReflectX + Rotate => Everything
            // ReflectY + Rotate => Everything
            // Everything => Everything
            
            // Identity is always included


            // If no rotation, handle reflections separately
            // ReflectX => ReflectX
            // ReflectY => ReflectY
            // ReflectX + ReflectY => ReflectX, ReflectY
            if (!Rotate)
            {
                var result = new List<PatternTransformation>()
                {
                    new PatternTransformation(0, false),
                };
                
                if (MirrorX)
                {
                    result.Add(new PatternTransformation(0, true));
                }

                if (MirrorY)
                {
                    result.Add(new PatternTransformation(2, true));
                }

                return result;
            }
            else
            {
                var result = new List<PatternTransformation>();

                for (int i = 0; i < 4; i++)
                {
                    result.Add(new PatternTransformation(i, false));
                    if (MirrorX || MirrorY)
                    {
                        result.Add(new PatternTransformation(i, true));
                    }
                }

                return result;
            }
        }
    }
}