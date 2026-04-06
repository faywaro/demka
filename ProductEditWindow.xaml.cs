using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using ShoeStoreWPF.Database;
using ShoeStoreWPF.Models;

namespace ShoeStoreWPF.Views
{
    public partial class ProductEditWindow : Window
    {
        private readonly Product _product;
        private string           _newImg;
        private static bool      _open;

        public ProductEditWindow(Product p)
        {
            if (_open)
            {
                MessageBox.Show("Окно редактирования уже открыто.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                Loaded += (s, e) => Close();
                return;
            }
            InitializeComponent();
            _product = p;
            _open    = true;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Заполняем ComboBox-ы: expression-body лямбда внутри ForEach
            DB.Query("SELECT name FROM categories    ORDER BY name", rd => rd.GetString(0))
              .ForEach(n => cmbCategory.Items.Add(n));
            DB.Query("SELECT name FROM manufacturers ORDER BY name", rd => rd.GetString(0))
              .ForEach(n => cmbManufacturer.Items.Add(n));
            DB.Query("SELECT name FROM suppliers ORDER BY name",
         rd => rd.GetString(0))
  .ForEach(n => cmbSupplier.Items.Add(n));

            if (_product == null)
            {
                Title      = "Добавление товара";
                lblId.Text = "ID: (авто)";
                ShowImg(null);
                return;
            }

            // Редактирование — заполняем поля
            Title                = "Редактирование товара";
            lblId.Text           = "ID: " + _product.Id;
            txtName.Text         = _product.Name;
            txtDesc.Text         = _product.Description;
            cmbSupplier.Text = _product.SupplierName;
            txtPrice.Text        = _product.Price.ToString("F2");
            txtUnit.Text         = _product.UnitName;
            txtQty.Text          = _product.Quantity.ToString();
            txtDiscount.Text     = _product.Discount.ToString("F2");
            cmbCategory.Text     = _product.CategoryName;
            cmbManufacturer.Text = _product.ManufacturerName;
            ShowImg(_product.ImagePath);
        }

        private void btnChooseImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Изображения|*.jpg;*.png;*.bmp" };
            if (dlg.ShowDialog() != true) return;

            string dest = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "images", Path.GetFileName(dlg.FileName));

            Directory.CreateDirectory(Path.GetDirectoryName(dest));

            //using (var src = System.Drawing.Image.FromFile(dlg.FileName))
            //using (var bmp = new System.Drawing.Bitmap(src, 300, 200))
           // {
            //    if (File.Exists(_product?.ImagePath))
            //        File.Delete(_product.ImagePath);
           //     bmp.Save(dest);
           // }

         //   _newImg = dest;
          //  ShowImg(dest);
        }

        // ── expression-body: метод из одного действия ──────────────────────────
        // Было:
        // private void ShowImg(string path)
        // {
        //     string stub = Path.Combine(...);
        //     string use  = File.Exists(path) ? path : stub;
        //     if (!File.Exists(use)) return;
        //     var bmp = new BitmapImage();
        //     ...
        // }
        // Оставляем тело — метод делает несколько действий, => не подходит
        private void ShowImg(string path)
        {
            string stub = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory, "Resources", "picture.png");
            string use = File.Exists(path) ? path : stub;
            if (!File.Exists(use)) return;

            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource   = new Uri(use, UriKind.Absolute);
            bmp.EndInit();
            imgProduct.Source = bmp;
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(txtName.Text))
            { Warn("Введите название товара.", txtName); return; }

            if (!decimal.TryParse(txtPrice.Text, out decimal pr) || pr < 0)
            { Warn("Цена — число ≥ 0. Пример: 1999.99", txtPrice); return; }

            if (!int.TryParse(txtQty.Text, out int qty) || qty < 0)
            { Warn("Количество — целое число ≥ 0.", txtQty); return; }

            if (!decimal.TryParse(txtDiscount.Text, out decimal disc) || disc < 0 || disc > 100)
            { Warn("Скидка — число от 0 до 100.", txtDiscount); return; }

            // Параметры — один метод для INSERT и UPDATE
            string img = _newImg ?? _product?.ImagePath;

            void AddParams(Npgsql.NpgsqlCommand cmd)
            {
                cmd.Parameters.AddWithValue("n",    txtName.Text.Trim());
                cmd.Parameters.AddWithValue("c",    cmbCategory.Text.Trim());
                cmd.Parameters.AddWithValue("d",    txtDesc.Text.Trim());
                cmd.Parameters.AddWithValue("m",    cmbManufacturer.Text.Trim());
                cmd.Parameters.AddWithValue("s", cmbSupplier.Text.Trim());
                cmd.Parameters.AddWithValue("p",    pr);
                cmd.Parameters.AddWithValue("u",    txtUnit.Text.Trim());
                cmd.Parameters.AddWithValue("q",    qty);
                cmd.Parameters.AddWithValue("disc", disc);
                cmd.Parameters.AddWithValue("img",  (object)img ?? DBNull.Value);
            }

            if (_product == null)
            {
                DB.Execute(@"
                    INSERT INTO products
                        (name,category_id,description,manufacturer_id,supplier_id,
                         price,unit_id,quantity,discount,image_path)
                    VALUES
                        (@n,(SELECT id FROM categories    WHERE name=@c),@d,
                         (SELECT id FROM manufacturers   WHERE name=@m),
                         (SELECT id FROM suppliers       WHERE name=@s),
                         @p,(SELECT id FROM units        WHERE name=@u),
                         @q,@disc,@img)",
                    AddParams);
            }
            else
            {
                DB.Execute(@"
                    UPDATE products SET
                        name=@n,
                        category_id=(SELECT id FROM categories    WHERE name=@c),
                        description=@d,
                        manufacturer_id=(SELECT id FROM manufacturers WHERE name=@m),
                        supplier_id=(SELECT id FROM suppliers     WHERE name=@s),
                        price=@p,
                        unit_id=(SELECT id FROM units             WHERE name=@u),
                        quantity=@q, discount=@disc, image_path=@img
                    WHERE id=@id",
                    cmd => { AddParams(cmd); cmd.Parameters.AddWithValue("id", _product.Id); });
            }

            MessageBox.Show("Сохранено!", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
            DialogResult = true;
            Close();
        }

        // ── expression-body: однострочные обработчики ─────────────────────────
        private void btnCancel_Click(object sender, RoutedEventArgs e)
        { DialogResult = false; Close(); }

        // ── expression-body: освобождение флага ───────────────────────────────
        // Было: private void Window_Closed(...) { _open = false; }
        // Стало:
        private void Window_Closed(object sender, EventArgs e) => _open = false;

        // ── expression-body: вспомогательный метод ────────────────────────────
        // Было:
        // private void Warn(string msg, Control c)
        // {
        //     MessageBox.Show(msg, "Ошибка", ...);
        //     c.Focus();
        // }
        // Два действия — оставляем тело, но в одну строку
        private void Warn(string msg, System.Windows.Controls.Control c)
        { MessageBox.Show(msg, "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning); c.Focus(); }
    }
}
