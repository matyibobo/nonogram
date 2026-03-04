using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WpfApp2
{
    public partial class MainWindow : Window
    {
        private int[,]? megoldas;
        private int[,]? jatekAllapot;
        private int meret;
        private Button[,]? gombok;
        private List<string> tabla = new List<string>();
        private int hibak = 0;
        private int helyesek = 0;
        private int osszesHelyes = 0;
        private System.Windows.Threading.DispatcherTimer? idoTimer;
        private int masodpercek = 0;

        public MainWindow()
        {
            InitializeComponent();
            idoTimer = new System.Windows.Threading.DispatcherTimer();
            idoTimer.Interval = TimeSpan.FromSeconds(1);
            idoTimer.Tick += (s, e) =>
            {
                masodpercek++;
                int perc = masodpercek / 60;
                int mp = masodpercek % 60;
                IdoText.Text = $"Idő: {perc:00}:{mp:00}";
            };
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog opf = new OpenFileDialog();
            opf.Filter = "Szöveges Fájlok|*.txt;*.csv";
            if (opf.ShowDialog() == false) return;

            tabla.Clear();
            foreach (string sor in File.ReadLines(opf.FileName))
            {
                string[] adatok = sor.Split(";");
                string sorHaszn = "";
                adatok.ToList().ForEach(x => sorHaszn += x.Trim());
                tabla.Add(sorHaszn);
            }

            meret = tabla.Count;
            megoldas = new int[meret, meret];
            osszesHelyes = 0;
            for (int i = 0; i < meret; i++)
                for (int j = 0; j < meret; j++)
                {
                    megoldas[i, j] = j < tabla[i].Length && tabla[i][j] == '1' ? 1 : 0;
                    if (megoldas[i, j] == 1) osszesHelyes++;
                }

            jatekAllapot = new int[meret, meret];
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            if (megoldas == null) return;

            jatekTer.Children.Clear();
            jatekTer.ColumnDefinitions.Clear();
            jatekTer.RowDefinitions.Clear();

            oszlopClueGrid.Children.Clear();
            oszlopClueGrid.ColumnDefinitions.Clear();
            oszlopClueGrid.RowDefinitions.Clear();

            sorClueGrid.Children.Clear();
            sorClueGrid.ColumnDefinitions.Clear();
            sorClueGrid.RowDefinitions.Clear();

            gombok = new Button[meret, meret];
            jatekAllapot = new int[meret, meret];
            hibak = 0;
            helyesek = 0;
            masodpercek = 0;
            IdoText.Text = "Idő: 00:00";
            idoTimer?.Stop();
            idoTimer?.Start();
            FrissitSzamlalok();

            var sorClue = SzamitClueok(true);
            var oszlopClue = SzamitClueok(false);
            int maxOszlopClue = oszlopClue.Max(x => x.Count);
            int maxSorClue = sorClue.Max(x => x.Count);

            for (int j = 0; j < meret; j++)
                oszlopClueGrid.ColumnDefinitions.Add(new ColumnDefinition());
            for (int k = 0; k < maxOszlopClue; k++)
                oszlopClueGrid.RowDefinitions.Add(new RowDefinition());

            for (int j = 0; j < meret; j++)
            {
                var clueList = oszlopClue[j];
                for (int k = 0; k < clueList.Count; k++)
                {
                    var tb = new TextBlock
                    {
                        Text = clueList[k].ToString(),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        FontWeight = FontWeights.Bold
                    };
                    int row = maxOszlopClue - clueList.Count + k;
                    Grid.SetRow(tb, row);
                    Grid.SetColumn(tb, j);
                    oszlopClueGrid.Children.Add(tb);
                }
            }

            for (int k = 0; k < maxSorClue; k++)
                sorClueGrid.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < meret; i++)
                sorClueGrid.RowDefinitions.Add(new RowDefinition());

            for (int i = 0; i < meret; i++)
            {
                var clueList = sorClue[i];
                for (int k = 0; k < clueList.Count; k++)
                {
                    var tb = new TextBlock
                    {
                        Text = clueList[k].ToString(),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Center,
                        FontWeight = FontWeights.Bold,
                        Margin = new Thickness(4, 0, 4, 0)
                    };
                    int col = maxSorClue - clueList.Count + k;
                    Grid.SetRow(tb, i);
                    Grid.SetColumn(tb, col);
                    sorClueGrid.Children.Add(tb);
                }
            }

            for (int i = 0; i < meret; i++)
                jatekTer.ColumnDefinitions.Add(new ColumnDefinition());
            for (int i = 0; i < meret; i++)
                jatekTer.RowDefinitions.Add(new RowDefinition());

            for (int i = 0; i < meret; i++)
            {
                for (int j = 0; j < meret; j++)
                {
                    Button temp = new Button();
                    temp.Tag = (i, j);
                    temp.Click += Cella_BalKlikk;
                    temp.MouseRightButtonDown += Cella_JobbKlikk;
                    Grid.SetColumn(temp, j);
                    Grid.SetRow(temp, i);
                    jatekTer.Children.Add(temp);
                    gombok[i, j] = temp;
                }
            }
        }

        private void Cella_BalKlikk(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not (int r, int c)) return;
            if (jatekAllapot![r, c] != 0) return;

            if (megoldas![r, c] == 1)
            {
                jatekAllapot[r, c] = 1;
                helyesek++;
                FrissitCella(r, c);
                FrissitSzamlalok();
                EllenorizGyozelem();
            }
            else
            {
                hibak++;
                jatekAllapot[r, c] = 3;
                FrissitCella(r, c);
                FrissitSzamlalok();

                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(600);
                timer.Tick += (s, args) =>
                {
                    timer.Stop();
                    jatekAllapot[r, c] = 0;
                    FrissitCella(r, c);
                };
                timer.Start();
            }
        }
        private void Cella_JobbKlikk(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not (int r, int c)) return;
            if (jatekAllapot![r, c] != 0) { e.Handled = true; return; }

            if (megoldas![r, c] == 0)
            {
                jatekAllapot[r, c] = 2;
                FrissitCella(r, c);
            }
            else
            {
                hibak++;
                jatekAllapot[r, c] = 3;
                FrissitCella(r, c);
                FrissitSzamlalok();

                var timer = new System.Windows.Threading.DispatcherTimer();
                timer.Interval = TimeSpan.FromMilliseconds(600);
                timer.Tick += (s, args) =>
                {
                    timer.Stop();
                    jatekAllapot[r, c] = 0;
                    FrissitCella(r, c);
                };
                timer.Start();
            }
            e.Handled = true;
        }

        private void FrissitCella(int r, int c)
        {
            var btn = gombok![r, c];
            switch (jatekAllapot![r, c])
            {
                case 1:
                    btn.Background = new SolidColorBrush(Colors.Black);
                    btn.Foreground = new SolidColorBrush(Colors.White);
                    btn.Content = "";
                    break;
                case 2:
                    btn.Background = new SolidColorBrush(Colors.White);
                    btn.Foreground = new SolidColorBrush(Colors.Black);
                    btn.Content = "X";
                    break;
                case 3:
                    btn.Background = new SolidColorBrush(Colors.Red);
                    btn.Foreground = new SolidColorBrush(Colors.White);
                    btn.Content = "✕";
                    break;
                default:
                    btn.Background = new SolidColorBrush(Colors.White);
                    btn.Foreground = new SolidColorBrush(Colors.Black);
                    btn.Content = "";
                    break;
            }
        }

        private void FrissitSzamlalok()
        {
            SzamlaloText.Text = $"Helyes: {helyesek} / {osszesHelyes}";
            HibaText.Text = $"Hibák: {hibak}";
        }

        private void EllenorizGyozelem()
        {
            if (helyesek == osszesHelyes)
            {
                idoTimer?.Stop();
                int perc = masodpercek / 60;
                int mp = masodpercek % 60;
                MessageBox.Show($"Gratulálok! Megoldottad a pályát!\nHibák száma: {hibak}\nIdő: {perc:00}:{mp:00}", "Győzelem!");
            }
        }

        private List<List<int>> SzamitClueok(bool sorok)
        {
            var eredmeny = new List<List<int>>();
            for (int i = 0; i < meret; i++)
            {
                var clue = new List<int>();
                int szamlalas = 0;
                for (int j = 0; j < meret; j++)
                {
                    int ertek = sorok ? megoldas![i, j] : megoldas![j, i];
                    if (ertek == 1) szamlalas++;
                    else if (szamlalas > 0) { clue.Add(szamlalas); szamlalas = 0; }
                }
                if (szamlalas > 0) clue.Add(szamlalas);
                if (clue.Count == 0) clue.Add(0);
                eredmeny.Add(clue);
            }
            return eredmeny;
        }
    }
}