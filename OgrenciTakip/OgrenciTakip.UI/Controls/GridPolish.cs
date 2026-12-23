using Krypton.Toolkit;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace OgrenciTakip.UI.Controls
{
    public static class GridPolish
    {
        private static readonly Dictionary<string, string> Headers = new()
        {
            ["KonuAdi"] = "Konu Adı",
            ["BitirmeTarihi"] = "Bitirme Tarihi",
            ["DenemeAdi"] = "Deneme Adı",
            ["Tur"] = "Tür",
            ["Dogru"] = "Doğru",
            ["Yanlis"] = "Yanlış",
            ["Bos"] = "Boş",
            ["Ogrenci"] = "Öğrenci",
            ["Sinav"] = "Sınav",
            ["Basari"] = "Başarı",
            ["Sure"] = "Süre",
            ["KitapAdi"] = "Kitap Adı",
            ["Ilerleme"] = "İlerleme"
        };

        /// <summary>Verilen ekrandaki tüm tabloları bulup düzenler.</summary>
        public static void Apply(Control root)
        {
            foreach (Control child in root.Controls)
            {
                if (child is DataGridView grid)
                    Polish(grid);
                else
                    Apply(child);
            }
        }

        private static void Polish(DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            if (grid is KryptonDataGridView krypton)
                krypton.StateCommon.Background.Color1 = Color.White;

            grid.DataBindingComplete += (s, e) => FixColumns(grid);
            FixColumns(grid);
        }

        private static void FixColumns(DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                string key = string.IsNullOrEmpty(column.DataPropertyName)
                    ? column.Name
                    : column.DataPropertyName;

                if (key == "Id")
                    column.Visible = false;
                else if (Headers.TryGetValue(key, out var title))
                    column.HeaderText = title;
            }
        }
    }
}
