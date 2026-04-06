using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ShoeStoreWPF.Database;
using ShoeStoreWPF.Models;

namespace ShoeStoreWPF.Views
{
    public partial class MainWindow : Window
    {
        private readonly User    _user;
        private List<Product>    _all = new List<Product>();

        // ── expression-body конструктор ────────────────────────────────────────
        // Было: public MainWindow(User user) { InitializeComponent(); _user = user; }
        // Осталось два действия — здесь оставляем тело, т.к. два оператора
        public MainWindow(User user) { InitializeComponent(); _user = user; }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            lblUserName.Text = _user.FullName + " (" + _user.RoleName + ")";

            bool admin   = IsAdmin();
            bool manager = IsManagerOrAdmin();

            pnlSearch.Visibility = manager ? Visibility.Visible  : Visibility.Collapsed;
            btnAdd.Visibility    = admin   ? Visibility.Visible  : Visibility.Collapsed;
            btnDelete.Visibility = admin   ? Visibility.Visible  : Visibility.Collapsed;

            cmbSupplier.Items.Add("Все поставщики");
            DB.Query("SELECT name FROM suppliers ORDER BY name", rd => rd.GetString(0))
              .ForEach(s => cmbSupplier.Items.Add(s));
            cmbSupplier.SelectedIndex = 0;

            new[] { "По умолчанию", "Кол-во ↑", "Кол-во ↓" }
                .ToList().ForEach(s => cmbSort.Items.Add(s));
            cmbSort.SelectedIndex = 0;

            LoadProducts();
        }

        // ── Вспомогательные методы: expression-body ───────────────────────────
        // Было:
        // private bool IsAdmin() { return _user.RoleName == "Администратор"; }
        // private bool IsManagerOrAdmin() { return _user.RoleName == "Менеджер" || IsAdmin(); }
        // Стало: одна строка без return и фигурных скобок
        private bool IsAdmin()          => _user.RoleName == "Администратор";
        private bool IsManagerOrAdmin() => _user.RoleName == "Менеджер" || IsAdmin();
        private string Stub()           => Path.Combine(
            System.AppDomain.CurrentDomain.BaseDirectory, "Resources", "picture.png");

        private void LoadProducts()
        {
            _all = DB.Query(@"
                SELECT p.id,p.name,c.name,p.description,m.name,s.name,
                       p.price,u.name,p.quantity,p.discount,p.image_path
                FROM   products p
                JOIN   categories    c ON p.category_id     = c.id
                JOIN   manufacturers m ON p.manufacturer_id = m.id
                JOIN   suppliers     s ON p.supplier_id     = s.id
                JOIN   units         u ON p.unit_id         = u.id
                ORDER  BY p.name",
                rd => {
                    string img = rd.IsDBNull(10) ? Stub() : rd.GetString(10);
                    if (!File.Exists(img)) img = Stub();
                    return new Product {
                        Id               = rd.GetInt32(0),
                        Name             = rd.GetString(1),
                        CategoryName     = rd.GetString(2),
                        Description      = rd.IsDBNull(3) ? "" : rd.GetString(3),
                        ManufacturerName = rd.GetString(4),
                        SupplierName     = rd.GetString(5),
                        Price            = rd.GetDecimal(6),
                        UnitName         = rd.GetString(7),
                        Quantity         = rd.GetInt32(8),
                        Discount         = rd.GetDecimal(9),
                        ImagePath        = img
                    };
                });
            ApplyFilters();
        }

        private void ApplyFilters()
        {
            string q  = txtSearch.Text.Trim().ToLower();
            string sp = cmbSupplier.SelectedItem?.ToString() ?? "Все поставщики";
            string so = cmbSort.SelectedItem?.ToString() ?? "";

            var list = _all
                .Where(p => sp == "Все поставщики" || p.SupplierName == sp)
                .Where(p => string.IsNullOrEmpty(q) ||
                    new[] { p.Name, p.CategoryName, p.Description,
                            p.ManufacturerName, p.SupplierName, p.UnitName }
                    .Any(f => (f ?? "").ToLower().Contains(q)));

            dgvProducts.ItemsSource = (
                so == "Кол-во ↑" ? list.OrderBy(p => p.Quantity) :
                so == "Кол-во ↓" ? list.OrderByDescending(p => p.Quantity) :
                                   list
            ).ToList();
        }

        private void dgvProducts_LoadingRow(object sender, DataGridRowEventArgs e)
        {
            if (!(e.Row.DataContext is Product p)) return;
            e.Row.Background = p.Quantity == 0
                ? Brushes.LightBlue
                : p.Discount > 15
                    ? new SolidColorBrush(Color.FromRgb(46, 139, 87))
                    : Brushes.White;
            e.Row.Foreground = (p.Discount > 15 && p.Quantity > 0)
                ? Brushes.White : Brushes.Black;
        }

        // ── Обработчики событий: expression-body ──────────────────────────────
        // Было:
        // private void txtSearch_TextChanged(...) { ApplyFilters(); }
        // Стало: => без тела
        private void txtSearch_TextChanged(object s, TextChangedEventArgs e)      => ApplyFilters();
        private void cmbSupplier_SelectionChanged(object s, SelectionChangedEventArgs e) => ApplyFilters();
        private void cmbSort_SelectionChanged(object s, SelectionChangedEventArgs e)     => ApplyFilters();

        private void dgvProducts_MouseDoubleClick(object s,
            System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!IsAdmin()) return;
            if (!(dgvProducts.SelectedItem is Product p)) return;
            if (new ProductEditWindow(p) { Owner = this }.ShowDialog() == true)
                LoadProducts();
        }

        // ── Кнопки: expression-body где возможно ──────────────────────────────
        private void btnAdd_Click(object s, RoutedEventArgs e)
        {
            if (new ProductEditWindow(null) { Owner = this }.ShowDialog() == true)
                LoadProducts();
        }

        private void btnDelete_Click(object s, RoutedEventArgs e)
        {
            if (!(dgvProducts.SelectedItem is Product p))
            {
                MessageBox.Show("Выберите товар для удаления.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show($"Удалить \"{p.Name}\"?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            long cnt = (long)DB.Scalar(
                "SELECT COUNT(*) FROM order_items WHERE product_id=@id",
                cmd => cmd.Parameters.AddWithValue("id", p.Id));

            if (cnt > 0)
            {
                MessageBox.Show($"Нельзя удалить — товар присутствует в {cnt} заказе(ах).",
                    "Удаление невозможно", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            DB.Execute("DELETE FROM products WHERE id=@id",
                cmd => cmd.Parameters.AddWithValue("id", p.Id));

            MessageBox.Show("Товар удалён.", "Успех",
                MessageBoxButton.OK, MessageBoxImage.Information);
            LoadProducts();
        }

        // ── Выйти: expression-body ─────────────────────────────────────────────
        // Было: private void btnLogout_Click(...) { new LoginWindow().Show(); Close(); }
        // Два оператора — оставляем тело, но в одну строку
        private void btnLogout_Click(object s, RoutedEventArgs e)
        { new LoginWindow().Show(); Close(); }
    }
}
