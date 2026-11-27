using System;

namespace Frigga
{
    /// <summary>
    /// Type of grid element. See the GridElement class.
    /// </summary>
    public enum GridElementType
    {
        Cell,
        Edge,
        Corner
    }
    
    /// <summary>
    /// Enumerates all grid element types from the perspective of a single fixed cell.
    /// Is used to simplify storing information regarding inside rules.
    /// </summary>
    // TODO: this is only used in the editor and inside individual rules, we might want to get rid of it in the future but we would need to convert serialized data
    public enum GridElementEnumeration
    {
        Cell,
        EdgeTop,
        EdgeRight,
        EdgeBottom,
        EdgeLeft,
        CornerTopLeft,
        CornerTopRight,
        CornerBottomRight,
        CornerBottomLeft,
    }
}