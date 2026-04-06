using System.Windows;
using System.Windows.Input;
using ShoeStoreWPF.Database;
using ShoeStoreWPF.Models;

namespace ShoeStoreWPF.Views
{
    public partial class LoginWindow : Window
    {
        // ── Конструктор: одна строка через expression-body ────────────────────
        public LoginWindow() => InitializeComponent();

        // ── Enter в поле = нажатие кнопки Войти ──────────────────────────────
        // Было: private void Input_KeyDown(...) { if (e.Key == Key.Enter) TryLogin(); }
        // Стало: одна строка
        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) TryLogin();
        }

        // ── Кнопки: expression-body вместо тела с фигурными скобками ─────────
        // Было:
        // private void btnLogin_Click(object sender, RoutedEventArgs e) { TryLogin(); }
        // Стало:
        private void btnLogin_Click(object sender, RoutedEventArgs e) => TryLogin();

        private void btnGuest_Click(object sender, RoutedEventArgs e)
            => Open(new User { RoleName = "Гость", FirstName = "Гость" });

        // ── Логика входа ──────────────────────────────────────────────────────
        private void TryLogin()
        {
            string l = txtLogin.Text.Trim();
            string p = txtPassword.Password.Trim();

            if (string.IsNullOrEmpty(l) || string.IsNullOrEmpty(p))
            {
                ShowError("Введите логин и пароль.");
                return;
            }

            var users = DB.Query(
                "SELECT u.id,u.last_name,u.first_name,u.middle_name,u.login,r.name " +
                "FROM users u JOIN roles r ON u.role_id=r.id " +
                "WHERE u.login=@l AND u.password=@p",
                rd => new User {
                    Id         = rd.GetInt32(0),
                    LastName   = rd.GetString(1),
                    FirstName  = rd.GetString(2),
                    MiddleName = rd.IsDBNull(3) ? "" : rd.GetString(3),
                    Login      = rd.GetString(4),
                    RoleName   = rd.GetString(5)
                },
                cmd => {
                    cmd.Parameters.AddWithValue("l", l);
                    cmd.Parameters.AddWithValue("p", p);
                });

            if (users.Count == 0) { ShowError("Неверный логин или пароль."); return; }

            Open(users[0]);
        }

        // ── Вспомогательные методы: expression-body ───────────────────────────
        // Было:
        // private void Open(User user) { new MainWindow(user).Show(); Close(); }
        // Стало: одна строка, нет лишних скобок и return
        private void Open(User user) { new MainWindow(user).Show(); Close(); }

        private void ShowError(string msg)
        {
            lblError.Text       = msg;
            lblError.Visibility = Visibility.Visible;
        }
    }
}
