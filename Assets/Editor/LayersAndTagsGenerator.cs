using System.IO;
using UnityEditor;
using UnityEngine;


/// <summary>
/// Editor script that automatically generates static classes for Tags, Layers, Sorting Layers, and Rendering Layers
/// </summary>
public class LayersAndTagsGenerator : AssetPostprocessor {

	/// <summary>
	/// Path where the generated classes will be stored.
	/// </summary>
	private const string GENERATED_PATH = "Assets/Scripts/Generated";

	static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths) {
		foreach (string asset in importedAssets) {
			if (asset == "ProjectSettings/TagManager.asset") {

				if (!Directory.Exists(GENERATED_PATH)) {
					Directory.CreateDirectory(GENERATED_PATH);
				}
				GenerateTagsClass();
				GenerateLayersClass();
				GenerateSortingLayersClass();
				GenerateRenderingLayersClass();
				AssetDatabase.Refresh();
				return;
			}
		}
	}

	private static void GenerateTagsClass() {
		string[] tags = UnityEditorInternal.InternalEditorUtility.tags;

		using (StreamWriter writer = new StreamWriter(Path.Combine(GENERATED_PATH, "Tags.cs"))) {
			writer.WriteLine("// This class is auto-generated. Do not modify manually.");
			writer.WriteLine();
			writer.WriteLine("/// <summary>");
			writer.WriteLine("/// Contains all the tags in the project as string constants.");
			writer.WriteLine("/// </summary>");
			writer.WriteLine("[System.CodeDom.Compiler.GeneratedCode(\"James McKenzie Portfolio\", \"1.0.0\")]");
			writer.WriteLine("public static partial class Tags {");

			foreach (string tag in tags) {
				string safeTagName = MakeNameSafeForCode(tag);
				writer.WriteLine($"    public const string {safeTagName} = \"{tag}\";");
			}

			writer.WriteLine("}");
		}
	}

	private static void GenerateLayersClass() {
		string[] layers = UnityEditorInternal.InternalEditorUtility.layers;

		using (StreamWriter writer = new StreamWriter(Path.Combine(GENERATED_PATH, "Layers.cs"))) {
			writer.WriteLine("// This class is auto-generated. Do not modify manually.");
			writer.WriteLine();
			writer.WriteLine("/// <summary>");
			writer.WriteLine("/// Contains all the layers in the project represented by their layer number, (not the bitmask value.)");
			writer.WriteLine("/// </summary>");
			writer.WriteLine("[System.CodeDom.Compiler.GeneratedCode(\"James McKenzie Portfolio\", \"1.0.0\")]");
			writer.WriteLine("public static partial class Layers {");

			int layerIndex = 0;
			foreach (string layer in layers) {
				string safeLayerName = MakeNameSafeForCode(layer);
				writer.WriteLine($"    public const int {safeLayerName} = {layerIndex};");
				layerIndex++;
			}

			writer.WriteLine("}");
		}
	}

	private static void GenerateSortingLayersClass() {

		using (StreamWriter writer = new StreamWriter(Path.Combine(GENERATED_PATH, "SortingLayers.cs"))) {
			writer.WriteLine("// This class is auto-generated. Do not modify manually.");
			writer.WriteLine();
			writer.WriteLine("/// <summary>");
			writer.WriteLine("/// Contains all the sorting layers in the project as string constants.");
			writer.WriteLine("/// </summary>");
			writer.WriteLine("[System.CodeDom.Compiler.GeneratedCode(\"James McKenzie Portfolio\", \"1.0.0\")]");
			writer.WriteLine("public static partial class SortingLayers {");

			foreach (SortingLayer sortingLayer in SortingLayer.layers) {
				string safeName = MakeNameSafeForCode(sortingLayer.name);
				writer.WriteLine($"    public const string {safeName} = \"{sortingLayer.name}\";");
			}
			
			writer.WriteLine("}");
		}
	}

	private static void GenerateRenderingLayersClass() {

		using (StreamWriter writer = new StreamWriter(Path.Combine(GENERATED_PATH, "RenderingLayers.cs"))) {
			writer.WriteLine("// This class is auto-generated. Do not modify manually.");
			writer.WriteLine();
			writer.WriteLine("/// <summary>");
			writer.WriteLine("/// Contains all the rendering layers in the project as string constants.");
			writer.WriteLine("/// </summary>");
			writer.WriteLine("[System.CodeDom.Compiler.GeneratedCode(\"James McKenzie Portfolio\", \"1.0.0\")]");
			writer.WriteLine("public static partial class RenderingLayers {");

			foreach (string renderingLayer in RenderingLayerMask.GetDefinedRenderingLayerNames()) {
				string safeName = MakeNameSafeForCode(renderingLayer);
				writer.WriteLine($"    public const string {safeName} = \"{renderingLayer}\";");
			}

			writer.WriteLine("}");
		}
	}

	/// <summary>
	/// Replaces characters that are invalid in code identifiers with underscores.
	/// </summary>
	private static string MakeNameSafeForCode(string name) {
		const string INVALID_CHARS = " `~!@#$%^&*()-=+[]{}\\/?,.<>|'\";:";
		string newName = name;

		foreach (char c in INVALID_CHARS) {
			newName = newName.Replace(c.ToString(), "_");
		}
		return newName;
	}
}
