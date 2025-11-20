using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WordSearchApp
{
    public partial class MainForm : Form
    {
        private Dictionary<string, List<MatchInfo>> matchesByFile =
            new Dictionary<string, List<MatchInfo>>();

        public MainForm()
        {
            InitializeComponent();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            FolderBrowserDialog dlg = new FolderBrowserDialog();
            try
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                    txtDirectory.Text = dlg.SelectedPath;
            }
            finally
            {
                dlg.Dispose();
            }
        }

        private async void btnSearch_Click(object sender, EventArgs e)
        {
            lvResults.Items.Clear();
            rtbOutput.Clear();

            string dir = txtDirectory.Text;
            string pattern = txtPattern.Text;

            if (!Directory.Exists(dir))
            {
                MessageBox.Show("Неверный путь.");
                return;
            }

            if (string.IsNullOrWhiteSpace(pattern))
            {
                MessageBox.Show("Введите слово или шаблон!");
                return;
            }

            btnSearch.Enabled = false;

            try
            {
                await SearchAsync(dir, pattern);
            }
            finally
            {
                btnSearch.Enabled = true;
            }

            FillListView();
        }

        private Task SearchAsync(string directory, string pattern)
        {
            return Task.Run(delegate
            {
                Regex regex = new Regex(pattern, RegexOptions.IgnoreCase);

                matchesByFile.Clear();

                string[] files = Directory.GetFiles(directory, "*.*", SearchOption.AllDirectories);

                foreach (string file in files)
                {
                    var lines = File.ReadAllLines(file);
                    var matchList = new List<MatchInfo>();
                    var matchedIndices = new List<int>();

                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (regex.IsMatch(lines[i]))
                        {
                            matchedIndices.Add(i);
                        }
                    }

                    foreach (int idx in matchedIndices)
                    {
                        int start = Math.Max(0, idx - 1);
                        int end = Math.Min(lines.Length - 1, idx + 1);

                        for (int lineNum = start; lineNum <= end; lineNum++)
                        {
                            MatchInfo m = new MatchInfo();
                            m.FilePath = file;
                            m.LineNumber = lineNum + 1;
                            m.LineText = lines[lineNum];
                            matchList.Add(m);
                        }
                    }

                    if (matchList.Count > 0)
                    {
                        matchesByFile[file] = matchList;
                    }
                }
            });
        }

        private void FillListView()
        {
            lvResults.Items.Clear();

            foreach (var kv in matchesByFile)
            {
                string file = kv.Key;
                List<MatchInfo> matchList = kv.Value;

                for (int i = 0; i < matchList.Count; i++)
                {
                    MatchInfo m = matchList[i];

                    // Строки с совпадением
                    if (Regex.IsMatch(m.LineText, txtPattern.Text, RegexOptions.IgnoreCase))
                    {
                        ListViewItem item = new ListViewItem(Path.GetFileName(file));
                        item.SubItems.Add("1");
                        item.SubItems.Add(m.LineNumber.ToString());
                        item.Tag = new Tuple<string, int>(file, m.LineNumber - 1);
                        lvResults.Items.Add(item);
                    }
                }
            }
        }

        private void lvResults_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvResults.SelectedItems.Count == 0)
                return;

            rtbOutput.Clear();

            var tag = lvResults.SelectedItems[0].Tag as Tuple<string, int>;
            if (tag == null) return;

            string file = tag.Item1;
            int lineIndex = tag.Item2; // индекс строки в файле

            string[] lines = File.ReadAllLines(file);

            int start = Math.Max(0, lineIndex - 1);
            int end = Math.Min(lines.Length - 1, lineIndex + 1);

            for (int i = start; i <= end; i++)
            {
                rtbOutput.AppendText(lines[i] + Environment.NewLine);
            }
        }
        private void btnSave_Click(object sender, EventArgs e)
        {
            if (lvResults.SelectedItems.Count == 0)
            {
                MessageBox.Show("Выберите строку для сохранения.");
                return;
            }

            var tag = lvResults.SelectedItems[0].Tag as Tuple<string, int>;
            if (tag == null)
            {
                MessageBox.Show("Не удалось получить путь к файлу.");
                return;
            }

            string filePath = tag.Item1;
            int lineIndex = tag.Item2; // индекс выбранной строки

            try
            {
                List<string> lines = new List<string>(File.ReadAllLines(filePath));

                // Разделяет текст на строки
                string[] editedLines = rtbOutput.Lines;

                // Определяет диапозон
                int start = Math.Max(0, lineIndex - 1);
                int end = Math.Min(lines.Count - 1, lineIndex + 1);

                lines.RemoveRange(start, end - start + 1);

                lines.InsertRange(start, editedLines);

                File.WriteAllLines(filePath, lines);

                MessageBox.Show("Файл успешно сохранен.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }


    }
}
