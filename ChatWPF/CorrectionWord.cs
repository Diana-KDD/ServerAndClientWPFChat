using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace ChatWPF
{
    public class CorrectionWord
    {
        List<string> wordsDictionary = new List<string>();
        HashSet<string> wordsSet = new HashSet<string>();
        Dictionary<char, Dictionary<int, List<String>>> multiLevelIndex = new();
        AdornerLayer? adornerLayer;
        private List<SpellingErrorAdorner> activeAdorners = new List<SpellingErrorAdorner>();

        Char[] separators = new[] { ' ', '.', ',', '!', '?', '\n', '\r' };

        public CorrectionWord()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            LoadingDictionary();
        }

        private void LoadingDictionary()
        {
            string executablePath = AppDomain.CurrentDomain.BaseDirectory;
            string filePath = Path.Combine(executablePath, "dictionary.txt");

            string content = File.ReadAllText(filePath, Encoding.GetEncoding(1251));
            string[] words = content.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            wordsDictionary = new List<string>(words);
            wordsSet = new HashSet<string>(words);
            wordsDictionary.Sort();

            foreach (string word in wordsDictionary)
            {
                if (String.IsNullOrEmpty(word)) continue;

                char firstLetter = word[0];
                int length = word.Length;

                if (!multiLevelIndex.ContainsKey(firstLetter))
                    multiLevelIndex[firstLetter] = new Dictionary<int, List<string>>();

                if (!multiLevelIndex[firstLetter].ContainsKey(length))
                    multiLevelIndex[firstLetter][length] = new List<string>();

                multiLevelIndex[firstLetter][length].Add(word);
            }
        }

        public void ProcessText(TextBox textBox)
        {
            ClearAllUnderlines();

            string contentTextBox = textBox.Text;

            if (contentTextBox.Length > 0)
            {
                string word = "";

                if (separators.Contains(contentTextBox[contentTextBox.Length - 1]))
                {
                    for (int i = 0; i < contentTextBox.Length; i++)
                    {
                        if (separators.Contains(contentTextBox[i]))
                        {
                            if (word.Length > 3)
                            {
                                CheckWord(textBox, word.ToLower(), i - word.Length);
                            }

                            word = "";
                        }
                        else
                        {
                            word += contentTextBox[i];
                        }
                    }
                }

                if (word.Length > 3)
                {
                    CheckWord(textBox, word.ToLower(), contentTextBox.Length - word.Length);
                    word = "";
                }
            }
        }

        public async void CheckWord(TextBox textBox, string word, int indexStart)
        {
            if (String.IsNullOrEmpty(word) || word.Length < 3)
                return;

            if (wordsSet.Contains(word))
                return;

            if (adornerLayer == null)
            {
                adornerLayer = AdornerLayer.GetAdornerLayer(textBox);
                if (adornerLayer == null) return;
            }

            adornerLayer = AdornerLayer.GetAdornerLayer(textBox);

            if (adornerLayer == null)
            {
                MessageBox.Show("Не удалось получить AdornerLayer");
                return;
            }

            var adorner = new SpellingErrorAdorner(textBox, indexStart, word.Length);
            adornerLayer.Add(adorner);
            activeAdorners.Add(adorner);
        }

        public bool CheckWordInDictionary(string word)
        {
            if (String.IsNullOrEmpty(word) || word.Length < 3)
                return true;

            if (wordsSet.Contains(word))
                return true;

            return false;
        }

        public async Task<List<String>> SearchCorrectWords(string word)
        {
            try
            {
                List<String> listClosestWords = await Task.Run(() =>
                {
                    char firstLetter = word[0];
                    int length = word.Length;

                    List<String> presumptiveWords = new List<String>();

                    if (multiLevelIndex.ContainsKey(firstLetter))
                    {
                        var dictionaryByfirstLetter = multiLevelIndex[firstLetter];

                        for (int l = length - 2; l <= length + 3; l++)
                        {
                            if (dictionaryByfirstLetter.ContainsKey(l))
                            {
                                presumptiveWords.AddRange(dictionaryByfirstLetter[l]);
                            }
                        }
                    }

                    List<String> listClosestWords = new List<String>();

                    if (presumptiveWords.Count == 0) new List<String>();

                    Dictionary<int, List<String>> dictionaryLevenshteinDistance = new Dictionary<int, List<String>>();

                    foreach (string word2 in presumptiveWords)
                    {
                        int result = LevenshteinDistance(word, word2);

                        if (!dictionaryLevenshteinDistance.ContainsKey(result))
                            dictionaryLevenshteinDistance[result] = new List<String>();

                        dictionaryLevenshteinDistance[result].Add(word2);
                    }

                    int minDistance = dictionaryLevenshteinDistance.Keys.Min();

                    listClosestWords = dictionaryLevenshteinDistance[minDistance];

                    return listClosestWords;
                });

                if (listClosestWords.Count == 0) return listClosestWords;

                return listClosestWords;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
                return new List<string>();
            }
        }

        public int LevenshteinDistance(string word1, string word2)
        {
            var m = new int[word1.Length + 1, word2.Length + 1];

            for (var i = 0; i < word1.Length + 1; i++)
                m[i, 0] = i;
            for (var j = 0; j < word2.Length + 1; j++)
                m[0, j] = j;


            for (var i = 1; i < word1.Length + 1; i++)
            {
                for (var j = 1; j < word2.Length + 1; j++)
                {
                    m[i, j] = Math.Min(Math.Min(m[i - 1, j] + 1, m[i, j - 1] + 1),
                        m[i - 1, j - 1] + ((word1[i - 1] == word2[j - 1]) ? 0 : 1));
                }
            }

            return m[word1.Length, word2.Length];
        }

        public void ClearAllUnderlines()
        {
            if (adornerLayer != null && activeAdorners.Any())
            {
                foreach (var adorner in activeAdorners)
                    adornerLayer.Remove(adorner);
                activeAdorners.Clear();
            }
        }

        public string FindWordAtPosition(string text, int charIndex)
        {
            if (string.IsNullOrEmpty(text) || charIndex < 0 || charIndex >= text.Length)
                return "";

            int start = charIndex;
            while (start > 0 && !separators.Contains(text[start - 1]))
            {
                start--;
            }

            int end = charIndex;
            while (end < text.Length - 1 && !separators.Contains(text[end + 1]))
            {
                end++;
            }
            return text.Substring(start, end - start + 1);
        }

        public void ReplaceWord(TextBox textBox, string wrongWord, string correctWord)
        {
            if (textBox == null || string.IsNullOrEmpty(wrongWord) || string.IsNullOrEmpty(correctWord))
                return;

            string text = textBox.Text;

            int caretPosition = textBox.CaretIndex;

            int wordStart = caretPosition;
            while (wordStart > 0 && !separators.Contains(text[wordStart - 1]))
                wordStart--;

            int wordEnd = caretPosition;
            while (wordEnd < text.Length - 1 && !separators.Contains(text[wordStart - 1]))
                wordEnd++;

            string foundWord = text.Substring(wordStart, wordEnd - wordStart + 1);
            if (foundWord != wrongWord)
            {
                wordStart = text.IndexOf(wrongWord, StringComparison.Ordinal);
                if (wordStart < 0) return;
                wordEnd = wordStart + wrongWord.Length - 1;
            }

            string newText = text.Substring(0, wordStart) + correctWord + text.Substring(wordEnd + 1);
            textBox.Text = newText;

            int newCaretPosition = wordStart + correctWord.Length;
            textBox.CaretIndex = newCaretPosition;
        }

        public void AddWordToDictionary(TextBox textBox, string word)
        {
            try
            {
                if (string.IsNullOrEmpty(word))
                    return;


                string normalizedWord = word.ToLower().Trim();

                if (!wordsSet.Contains(normalizedWord))
                {
                    wordsSet.Add(normalizedWord);
                    wordsDictionary.Add(normalizedWord);

                    wordsDictionary.Sort();
                }
                else
                {
                    return;
                }

                SaveWordToFile(normalizedWord);

                textBox.Text = textBox.Text + " ";
                textBox.Text = textBox.Text.Substring(0, textBox.Text.Length - 1);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении слова в словарь: {ex.Message}");
            }
        }

        private void SaveWordToFile(string word)
        {
            try
            {
                string executablePath = AppDomain.CurrentDomain.BaseDirectory;
                string dictionaryPath = Path.Combine(executablePath, "dictionary.txt");

                using (StreamWriter writer = new StreamWriter(dictionaryPath, true, Encoding.GetEncoding(1251)))
                {
                    writer.WriteLine(word);
                }

                Debug.WriteLine($"Слово '{word}' дописано в файл");
                MessageBox.Show($"Слово '{word}' дописано в файл");

            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Ошибка при сохранении в файл: {ex.Message}");
                throw;
            }
        }

    }
}
