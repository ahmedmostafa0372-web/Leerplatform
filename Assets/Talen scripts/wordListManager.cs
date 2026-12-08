using System.IO;
using UnityEngine;

public class WordManager : MonoBehaviour
{
    public int selectedIndex;
    public WordList SelectedList => collection.lists[selectedIndex];
    public static WordManager Instance { get; private set; }

    public WordListCollection collection = new WordListCollection();

    string SavePath => Path.Combine(Application.persistentDataPath, "wordlists.json");

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public void AddList(WordList list)
    {
        collection.lists.Add(list);
        Save();
    }

    public void Save()
    {
        File.WriteAllText(SavePath, JsonUtility.ToJson(collection, true));
    }

    public void Load()
    {
        if (File.Exists(SavePath))
            collection = JsonUtility.FromJson<WordListCollection>(File.ReadAllText(SavePath));
    }
}