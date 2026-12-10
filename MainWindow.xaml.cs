using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace Toy
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (login == "" || password == "")
            {
                ShowLoginError("Введите логин и пароль.");
                return;
            }

            string userName;
            string roleCode;

            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    Users user = context.Users.Include(u => u.UserRoles).FirstOrDefault(u => u.Login == login);

                    if (user == null || user.Password != password)
                    {
                        ShowLoginError("Неверный логин или пароль. Проверьте данные и повторите вход.");
                        PasswordBox.Clear();
                        PasswordBox.Focus();
                        return;
                    }

                    userName = user.FullName;
                    roleCode = user.UserRoles.RoleCode;
                }
            }
            catch (EntityException)
            {
                ShowLoginError("Не удалось подключиться к базе ToyShop. Проверьте подключение и повторите вход.");
                return;
            }

            OpenCatalog(userName, roleCode);
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            OpenCatalog("Гость", null);
        }

        private void OpenCatalog(string userName, string roleCode)
        {
            CatalogWindow catalog = new CatalogWindow(userName, roleCode);
            catalog.Owner = this;

            LoginBox.Clear();
            PasswordBox.Clear();
            Hide();

            try
            {
                catalog.ShowDialog();
            }
            finally
            {
                Show();
                LoginBox.Focus();
            }
        }

        private void ShowLoginError(string message)
        {
            MessageBox.Show(this, message, "Ошибка входа",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
