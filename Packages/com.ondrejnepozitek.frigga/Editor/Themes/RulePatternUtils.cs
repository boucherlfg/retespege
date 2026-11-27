using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Frigga.Editor
{
    public static class RulePatternUtils
    {
        public static void StylePatternCell(PatternCell patternCell, Theme theme, VisualElement element)
        {
            var tile = theme.Tiles.FirstOrDefault(x => x.Value == Math.Abs(patternCell.Value));
            if (patternCell.Value == 0)
            {
                element.style.backgroundColor = new StyleColor(new Color(0, 0, 0, 0));
            }
            else
            {
                element.style.backgroundColor = tile?.Color ?? Color.black;
            }
            
            if (patternCell.Value < 0)
            {
                element.style.SetBorderColor(Color.red);
            }
            else
            {
                if (patternCell.Position == Vector2Int.zero)
                {
                    element.style.SetBorderColor(Color.white);
                }
                else
                {
                    element.style.SetBorderColor(new Color(0.4f, 0.4f, 0.4f));
                }
                
            }
        }
    }
}