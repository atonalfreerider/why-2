using System.IO;
using UnityEditor;
using UnityEngine;
using Why.Frontier;

namespace Why.EditorTools
{
    /// <summary>
    /// Finds the trees of the Why mode anew after its data has changed (<see cref="ChainPlaces"/>): some hundred tries for each year
    /// and each shape of the screen, the best kept beside the data. It takes some minutes.
    ///   Unity -batchmode -quit -projectPath . -executeMethod Why.EditorTools.ChainPlacesTool.Find
    /// </summary>
    public static class ChainPlacesTool
    {
        const int Tries = 800;

        [MenuItem("Why/Find the best trees")]
        public static void Find()
        {
            string Text(string path) => File.ReadAllText("Assets/Resources/" + path + ".json");
            string list = "Assets/Resources/" + ChainPlaces.Path + ".txt";
            File.WriteAllText(list, ChainPlaces.Find(ChainNet.Load(Text(ChainNet.Path), Text(ChainNet.PastPath), null), Tries));
            AssetDatabase.ImportAsset(list);
            Debug.Log("[Why] the best trees are in " + list);
        }
    }
}
