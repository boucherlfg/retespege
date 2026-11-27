using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Unity 6000.3.8f1: a [SerializeReference] list inside a managed reference is wiped from
// the asset when scripts recompile (single managed refs and plain serializable object
// lists survive). Boxing each reference in a plain serializable holder avoids the list path.
[Serializable]
public class Wrapper<T>
{
    [SerializeReference] public T value;
}
public enum RelationType
{
    Equal,
    NotEqual,
    LessThan,
    MoreThan,
    LessEqual,
    MoreEqual,
    IsIn,
    IsNotIn,
}
public enum FilterMode
{
    Include,
    Exclude,
}
public static class Utility
{
    public static int CountEnum<T>() where T : Enum => Enum.GetValues(typeof(T)).Length;
   
    public static T GetRandom<T>(this List<T> list) => list[UnityEngine.Random.Range(0, list.Count)];
  
    public static T GetGlobalComponent<T>() where T : Component
    {
        var comp = GameObject.FindAnyObjectByType<T>();

        if (!comp)
        {
            comp = new GameObject(typeof(T).Name).AddComponent<T>();
        }

        return comp;
    }
  
    public static bool TryGetUntil<T>(Func<T> generator, Func<T, bool> predicate, out T value, int tries = 10000)
    {
        value = generator();
        bool logged = false;
        for (int i = 0; i < tries; i++)
        {
            try
            {
                if (predicate(value))
                    return true;
                value = generator();
            }
            catch (Exception e)
            {
                if (!logged)
                {
                    Debug.LogException(e);
                    logged = true;
                }
                value = generator();
            }
        }
        return false;
    }
}