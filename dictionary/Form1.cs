using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace dictionary
{
    public partial class Form1 : Form
    {
        
        private const string StudentName = "У.Жавхлан";
        private const string StudentCode = "M.SW23D028";

        private readonly TextBox searchBox = new TextBox();
        private readonly TextBox englishBox = new TextBox();
        private readonly TextBox mongolianBox = new TextBox();
        private readonly TextBox russianBox = new TextBox();

        private readonly DataGridView grid = new DataGridView();
        private readonly Label countLabel = new Label();
        private readonly Button favoritesButton = new Button();

        private List<WordEntry> words = new List<WordEntry>();
        private Guid? selectedId;
        private bool favoritesOnly;

        // Windows хэрэглэгчийн хувийн өгөгдлийн хавтас.
        private readonly string dataPath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "JawhaaDictionary",
            "words.json");

        public Form1()
        {
            InitializeComponent();
            BuildInterface();

            try
            {
                LoadWords();
                RefreshGrid();
            }
            catch (Exception ex)
            {
                // Уншиж чадаагүй файлыг шинэ өгөгдлөөр дарж бичихгүй.
                Shown += (_, _) =>
                {
                    MessageBox.Show(
                        "Үгийн файлыг уншиж чадсангүй.\n\n" +
                        dataPath + "\n\n" + ex.Message,
                        "Алдаа",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);

                    Close();
                };
            }
        }

        private void BuildInterface()
        {
            Controls.Clear();

            Text = "Толь бичиг — Англи / Монгол / Орос";
            ClientSize = new Size(940, 500);
            Font = new Font("Segoe UI", 10F);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Color.WhiteSmoke;

            AddLabel("Хайх:", 15, 21);
            searchBox.SetBounds(75, 16, 565, 28);
            Controls.Add(searchBox);
            searchBox.TextChanged += (_, _) => RefreshGrid();

            AddButton("★ Санах", 655, 14, 115, ToggleFavorite);

            favoritesButton.Text = "Санасан үгс";
            favoritesButton.SetBounds(780, 14, 145, 32);
            favoritesButton.Click += (_, _) =>
            {
                favoritesOnly = !favoritesOnly;
                favoritesButton.Text = favoritesOnly
                    ? "Бүх үгс"
                    : "Санасан үгс";

                RefreshGrid();
            };
            Controls.Add(favoritesButton);

            grid.SetBounds(15, 60, 910, 300);
            grid.AutoGenerateColumns = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;

            AddColumn("English", "Англи");
            AddColumn("Mongolian", "Монгол");
            AddColumn("Russian", "Орос");

            grid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                DataPropertyName = nameof(WordEntry.Favorite),
                HeaderText = "★",
                FillWeight = 25
            });

            grid.SelectionChanged += (_, _) => FillInputs();
            Controls.Add(grid);

            AddLabel("Англи:", 15, 384);
            englishBox.SetBounds(75, 379, 220, 28);
            Controls.Add(englishBox);

            AddLabel("Монгол:", 310, 384);
            mongolianBox.SetBounds(385, 379, 220, 28);
            Controls.Add(mongolianBox);

            AddLabel("Орос:", 620, 384);
            russianBox.SetBounds(680, 379, 245, 28);
            Controls.Add(russianBox);

            AddButton("Нэмэх", 15, 425, 105, AddWord);
            AddButton("Засах", 130, 425, 105, EditWord);
            AddButton("Устгах", 245, 425, 105, DeleteWord);
            AddButton("Цэвэрлэх", 360, 425, 115, ClearInputs);
            AddButton("Тухай", 705, 425, 105, ShowAbout);
            AddButton("Гарах", 820, 425, 105, () => Close());

            countLabel.SetBounds(15, 468, 910, 25);
            Controls.Add(countLabel);
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label
            {
                Text = text,
                Location = new Point(x, y),
                AutoSize = true
            });
        }

        private void AddButton(
            string text, int x, int y, int width, Action action)
        {
            var button = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(width, 34)
            };

            button.Click += (_, _) => action();
            Controls.Add(button);
        }

        private void AddColumn(string property, string title)
        {
            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                DataPropertyName = property,
                HeaderText = title,
                SortMode = DataGridViewColumnSortMode.NotSortable
            });
        }

        private void LoadWords()
        {
            if (File.Exists(dataPath))
            {
                string json = File.ReadAllText(dataPath);

                words = JsonSerializer.Deserialize<List<WordEntry>>(json)
                    ?? throw new InvalidDataException(
                        "Үгийн файлын бүтэц буруу байна.");

                if (words.Any(w =>
                    w == null ||
                    string.IsNullOrWhiteSpace(w.English) ||
                    string.IsNullOrWhiteSpace(w.Mongolian) ||
                    string.IsNullOrWhiteSpace(w.Russian)) ||
                    words.Select(w => w.Id).Distinct().Count()
                        != words.Count)
                {
                    throw new InvalidDataException(
                        "Үгийн файлд буруу эсвэл давхардсан өгөгдөл байна.");
                }

                return;
            }

            words = new List<WordEntry>
            {
                NewWord("zero", "тэг", "ноль"),
                NewWord("one", "нэг", "один"),
                NewWord("two", "хоёр", "два"),
                NewWord("three", "гурав", "три"),
                NewWord("four", "дөрөв", "четыре"),
                NewWord("five", "тав", "пять"),
                NewWord("six", "зургаа", "шесть"),
                NewWord("seven", "долоо", "семь"),
                NewWord("eight", "найм", "восемь"),
                NewWord("nine", "ес", "девять"),
                NewWord("ten", "арав", "десять"),
                NewWord("book", "ном", "книга"),
                NewWord("student", "оюутан", "студент"),
                NewWord("teacher", "багш", "учитель"),
                NewWord("water", "ус", "вода")
            };

            WriteWords(words);
        }

        private static WordEntry NewWord(
            string english, string mongolian, string russian)
        {
            return new WordEntry
            {
                English = english,
                Mongolian = mongolian,
                Russian = russian
            };
        }

        private void WriteWords(List<WordEntry> entries)
        {
            Directory.CreateDirectory(
                Path.GetDirectoryName(dataPath)!);

            string json = JsonSerializer.Serialize(
                entries,
                new JsonSerializerOptions { WriteIndented = true });

            // Бичилт дууссаны дараа үндсэн файлыг солино.
            string temporaryPath = dataPath + ".tmp";
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, dataPath, true);
        }

        private void SaveChanges(List<WordEntry> next)
        {
            try
            {
                // Файлд амжилттай хадгалсны дараа дэлгэцийг шинэчилнэ.
                WriteWords(next);
                words = next;
                RefreshGrid();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Хадгалж чадсангүй. Өөрчлөлт хадгалагдаагүй.\n\n" +
                    ex.Message,
                    "Алдаа",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void RefreshGrid()
        {
            string query = searchBox.Text.Trim();

            var filtered = words.Where(w =>
                (!favoritesOnly || w.Favorite) &&
                (w.English.Contains(
                    query, StringComparison.OrdinalIgnoreCase) ||
                 w.Mongolian.Contains(
                    query, StringComparison.OrdinalIgnoreCase) ||
                 w.Russian.Contains(
                    query, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            grid.DataSource = filtered;
            ClearInputs();

            countLabel.Text =
                $"Нийт: {words.Count}   |   " +
                $"Харагдаж буй: {filtered.Count}   |   " +
                $"Санасан: {words.Count(w => w.Favorite)}";
        }

        private void FillInputs()
        {
            if (grid.SelectedRows.Count == 0)
                return;

            if (grid.SelectedRows[0].DataBoundItem is WordEntry word)
            {
                selectedId = word.Id;
                englishBox.Text = word.English;
                mongolianBox.Text = word.Mongolian;
                russianBox.Text = word.Russian;
            }
        }

        private void ClearInputs()
        {
            selectedId = null;
            englishBox.Clear();
            mongolianBox.Clear();
            russianBox.Clear();
            grid.ClearSelection();
            grid.CurrentCell = null;
        }

        private bool InputsAreValid(Guid? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(englishBox.Text) ||
                string.IsNullOrWhiteSpace(mongolianBox.Text) ||
                string.IsNullOrWhiteSpace(russianBox.Text))
            {
                MessageBox.Show("Гурван хэлний үгийг бүгдийг бичээрэй.");
                return false;
            }

            bool duplicate = words.Any(w =>
                w.Id != excludeId &&
                string.Equals(
                    w.English,
                    englishBox.Text.Trim(),
                    StringComparison.OrdinalIgnoreCase));

            if (duplicate)
            {
                MessageBox.Show(
                    "Энэ англи үг бүртгэлтэй байна. Засах товч ашиглаарай.");
                return false;
            }

            return true;
        }

        private WordEntry? SelectedWord()
        {
            var word = words.FirstOrDefault(w => w.Id == selectedId);

            if (word == null)
                MessageBox.Show("Хүснэгтээс нэг үг сонгоорой.");

            return word;
        }

        private void AddWord()
        {
            if (!InputsAreValid())
                return;

            var next = new List<WordEntry>(words);
            next.Add(NewWord(
                englishBox.Text.Trim(),
                mongolianBox.Text.Trim(),
                russianBox.Text.Trim()));

            SaveChanges(next);
        }

        private void EditWord()
        {
            var selected = SelectedWord();
            if (selected == null || !InputsAreValid(selected.Id))
                return;

            var replacement = new WordEntry
            {
                Id = selected.Id,
                English = englishBox.Text.Trim(),
                Mongolian = mongolianBox.Text.Trim(),
                Russian = russianBox.Text.Trim(),
                Favorite = selected.Favorite
            };

            var next = words.Select(w =>
                w.Id == selected.Id ? replacement : w).ToList();

            SaveChanges(next);
        }

        private void DeleteWord()
        {
            var selected = SelectedWord();
            if (selected == null)
                return;

            var answer = MessageBox.Show(
                $"“{selected.English}” үгийг устгах уу?",
                "Устгах",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer != DialogResult.Yes)
                return;

            SaveChanges(
                words.Where(w => w.Id != selected.Id).ToList());
        }

        private void ToggleFavorite()
        {
            var selected = SelectedWord();
            if (selected == null)
                return;

            var replacement = new WordEntry
            {
                Id = selected.Id,
                English = selected.English,
                Mongolian = selected.Mongolian,
                Russian = selected.Russian,
                Favorite = !selected.Favorite
            };

            SaveChanges(words.Select(w =>
                w.Id == selected.Id ? replacement : w).ToList());
        }

        private void ShowAbout()
        {
            MessageBox.Show(
                "Англи – Монгол – Орос толь бичиг\n\n" +
                $"Оюутны код: {StudentCode}\n" +
                $"Оюутан: {StudentName}\n\n" +
                "Өгөгдөл хадгалагдах файл:\n" + dataPath,
                "Программын тухай",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }

    public class WordEntry
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string English { get; set; } = "";
        public string Mongolian { get; set; } = "";
        public string Russian { get; set; } = "";
        public bool Favorite { get; set; }
    }
}