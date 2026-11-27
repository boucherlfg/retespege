using UnityEngine;

/// <summary>
/// Definition of a terrain type (brown, sand, water...): its name and tile sprite.
/// Create via Assets > Create > Terrain > Terrain Type.
/// </summary>
[CreateAssetMenu(menuName = "Terrain/Terrain Type", fileName = "NewTerrainType")]
public class TerrainTypeData : ScriptableObject
{
    [SerializeField] private string displayName;
    [SerializeField] private Sprite sprite;

    [Tooltip("Blocks movement (e.g. water): the generator adds a collider tilemap over these tiles.")]
    [SerializeField] private bool collidable;

    public bool Collidable => collidable;
    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public Sprite Sprite => sprite;
}
