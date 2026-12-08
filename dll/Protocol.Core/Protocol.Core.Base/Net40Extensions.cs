using System;

namespace System.Reflection
{
    /// <summary>.NET 4.0 沒有泛型的 GetCustomAttribute 擴充方法。</summary>
    internal static class Net40Extensions
    {
        public static T GetCustomAttribute<T>(this Type type) where T : Attribute
        {
            return (T)Attribute.GetCustomAttribute(type, typeof(T));
        }
    }
}
