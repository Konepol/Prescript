using UnityEditor;
using UnityEngine;

namespace Prescript.EditorTools
{
    /// <summary>
    /// Every model from Maya gets the smoothed outline normals the code-built ones have. Without them ToonShade's
    /// outline guesses a direction from the model's origin at its feet, and the ink slides off the silhouette.
    /// </summary>
    class OutlineNormalsImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/_Prescript/Models/")) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh) LowPoly.SmoothOutlineNormals(f.sharedMesh);
            foreach (var s in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (s.sharedMesh) LowPoly.SmoothOutlineNormals(s.sharedMesh);
        }
    }
}
