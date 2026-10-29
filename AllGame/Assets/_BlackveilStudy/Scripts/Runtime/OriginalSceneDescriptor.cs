using UnityEngine;

namespace BlackveilStudy.Gameplay
{
    /// <summary>Source identity for a reconstructed Raiders of Blackveil level.</summary>
    public sealed class OriginalSceneDescriptor : MonoBehaviour
    {
        [SerializeField] private int buildIndex;
        [SerializeField] private string sourceScene;
        [SerializeField] private int sourceObjectCount;

        public int BuildIndex => buildIndex;
        public string SourceScene => sourceScene;
        public int SourceObjectCount => sourceObjectCount;

        public void SetSource(int index, string path, int count)
        {
            buildIndex = index;
            sourceScene = path;
            sourceObjectCount = count;
        }
    }
}
