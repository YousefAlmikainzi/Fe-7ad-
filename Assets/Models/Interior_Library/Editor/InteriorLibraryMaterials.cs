// Interior Library: one shared material per name.
//
// By default Unity gives every FBX its own locked copies of its materials, and it skips the
// "Metallic" value of FBX files, so chrome, steel and brass look like plain gray plastic.
//
// Tools > Interior Library > Set Up Materials fixes both:
//   - It makes one editable material per name in Interior_Library/Materials.
//   - It lets every FBX of the library use them. Change "Walnut" once and all walnut follows.
//
// You can run it again after adding FBX files. Materials that already exist are left as they are.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class InteriorLibraryMaterials
{
    static readonly HashSet<string> Metals = new HashSet<string> { "Brass", "Metal_Chrome", "Metal_Steel", "Mirror" };

    [MenuItem("Tools/Interior Library/Set Up Materials")]
    static void SetUp()
    {
        // The library is the folder around this script's Editor folder.
        string script = AssetDatabase.FindAssets("InteriorLibraryMaterials t:MonoScript")
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .FirstOrDefault(path => path.EndsWith("/Editor/InteriorLibraryMaterials.cs"));
        if (script == null)
        {
            Debug.LogError("Keep this script in Interior_Library/Editor, so it can find the library.");
            return;
        }
        string root = script.Substring(0, script.Length - "/Editor/InteriorLibraryMaterials.cs".Length);
        string folder = root + "/Materials";
        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(root, "Materials");

        string[] models = AssetDatabase.FindAssets("t:Model", new[] { root })
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid)).Distinct().ToArray();

        // 1. Collect the materials that Unity made for each FBX and keep one shared copy of each.
        var shared = new Dictionary<string, Material>();
        var wanted = new Dictionary<string, List<string>>();
        foreach (string model in models)
        {
            var names = new List<string>();
            foreach (Material own in AssetDatabase.LoadAllAssetsAtPath(model).OfType<Material>())
            {
                names.Add(own.name);
                if (!shared.ContainsKey(own.name))
                    shared[own.name] = GetOrCreate(own, root);
            }
            if (names.Count > 0)
                wanted[model] = names;
        }
        AssetDatabase.SaveAssets();

        // 2. Point every FBX to the shared materials.
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var pair in wanted)
            {
                AssetImporter importer = AssetImporter.GetAtPath(pair.Key);
                foreach (string name in pair.Value)
                    importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), shared[name]);
                EditorUtility.SetDirty(importer);
                AssetDatabase.WriteImportSettingsIfDirty(pair.Key);
                AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        Debug.Log("Interior Library: " + wanted.Count + " models updated, " + (models.Length - wanted.Count)
            + " were already done. The shared materials are in " + folder);
    }

    static Material GetOrCreate(Material source, string root)
    {
        string path = root + "/Materials/" + source.name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null)
            return material;

        material = Object.Instantiate(source);      // same shader, texture, transparency and glow
        material.name = source.name;
        material.hideFlags = HideFlags.None;        // the copy inside the FBX is locked, this one is not
        if (Metals.Contains(source.name))
            material.SetFloat("_Metallic", 1f);

        // In case Unity did not find the texture by itself: T_<material name>, or the palette for small items.
        string texture = source.name.StartsWith("Color_") ? "T_Color_Palette" : "T_" + source.name;
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(root + "/Textures/" + texture + ".png");
        if (map != null && material.HasProperty("_BaseMap") && material.GetTexture("_BaseMap") == null)
        {
            material.SetTexture("_BaseMap", map);
            material.SetColor("_BaseColor", Color.white);
        }

        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
