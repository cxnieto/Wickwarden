using UnityEditor;

public static class Sample
{
    public static Catalog Catalog => AssetDatabase.LoadAssetAtPath<Catalog>("Assets/Wickwarden/Data/Catalog.asset");
    public static void Use() => Catalog.Use();
}
