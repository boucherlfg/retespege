public class Singleton<T> where T : Singleton<T>, new()
{
    private static T _value;
    public static T Instance => _value ??= new();
}