// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEngine;
using UnityEditor;
using UnityEditor.AssetImporters;

/// <summary>
/// Custom importer that treats .hapthick files as TextAssets so they can be assigned to fields.
/// </summary>

namespace Hapthicks.Editor
{
    [ScriptedImporter(1, "hapthick")]
    public class HapthickScriptedImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            // Read the .hapthick file as plain text
            string fileContent = System.IO.File.ReadAllText(ctx.assetPath);

            // Create a TextAsset to hold the data
            TextAsset textAsset = new TextAsset(fileContent);

            // Add it to the import context
            ctx.AddObjectToAsset("main", textAsset);
            ctx.SetMainObject(textAsset);
        }
    }
}