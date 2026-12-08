using System;
using System.Collections.Generic;

[Serializable]
public class WordPair
{
    public string word;
    public string translation;
}

[Serializable]
public class WordList
{
    public string title;
    public string languageFrom;
    public string languageTo;
    public List<WordPair> words = new List<WordPair>();
}

[Serializable]
public class WordListCollection
{
    public List<WordList> lists = new List<WordList>();
}