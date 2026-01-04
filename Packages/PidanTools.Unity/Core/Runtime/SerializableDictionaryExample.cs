using UnityEngine;
using PidanTools.Unity.Core;

namespace PidanTools.Unity.Core.Example
{
    /// <summary>
    /// SerializableDictionary 使用示例
    /// </summary>
    public class SerializableDictionaryExample : MonoBehaviour
    {
        [Header("基本类型字典")]
        public SerializableDictionary<string, int> stringToInt = new();
        public SerializableDictionary<int, string> intToString = new();
        
        [Header("复杂类型字典")]
        public SerializableDictionary<string, GameObject> nameToGameObject = new();
        public SerializableDictionary<string, Color> nameToColor = new();
        
        [Header("自定义类型字典")]
        public SerializableDictionary<string, CustomData> nameToCustomData = new();

        private void Start()
        {
            // 运行时使用，完全像普通 Dictionary
            stringToInt["Score"] = 100;
            stringToInt["Level"] = 5;
            
            if (stringToInt.TryGetValue("Score", out int score))
            {
                Debug.Log($"Score: {score}");
            }

            foreach (var kvp in stringToInt)
            {
                Debug.Log($"{kvp.Key}: {kvp.Value}");
            }
        }
    }

    [System.Serializable]
    public class CustomData
    {
        public string name;
        public int value;
        public Vector3 position;
    }
}
