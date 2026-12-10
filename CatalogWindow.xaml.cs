using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Toy
{
    public partial class CatalogWindow : Window
    {
        private readonly string userName;
        private readonly string roleCode;
        private List<Products> products = new List<Products>();

        private bool IsAdministrator => roleCode == "admin";
        private bool CanManage => IsAdministrator || roleCode == "manager";

        public CatalogWindow(string userName, string roleCode = null)
        {
            this.userName = userName;
            this.roleCode = roleCode;
            InitializeComponent();
            UserNameText.Text = userName;
            FilterPanel.Visibility = ActionsPanel.Visibility = CanManage ? Visibility.Visible : Visibility.Collapsed;
            AddButton.Visibility = EditButton.Visibility = DeleteButton.Visibility =
                IsAdministrator ? Visibility.Visible : Visibility.Collapsed;
            Loaded += (sender, args) => LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                using (var context = new ToyShopEntities())
                {
                    products = context.Products.Include(p => p.Categories).Include(p => p.Manufacturers)
                        .Include(p => p.Suppliers).Include(p => p.Units).AsNoTracking().ToList();

                    if (CanManage)
                    {
                        string selected = SupplierBox.SelectedItem as string;
                        var suppliers = context.Suppliers.OrderBy(p => p.SupplierName).Select(p => p.SupplierName).ToList();
                        suppliers.Insert(0, "Все поставщики");
                        SupplierBox.ItemsSource = suppliers;
                        SupplierBox.SelectedItem = suppliers.Contains(selected) ? selected : suppliers[0];
                    }
                }

                ApplyFilters();
            }
            catch (EntityException)
            {
                MessageBox.Show(this, "Не удалось загрузить товары. Проверьте подключение к базе ToyShop.",
                    "Ошибка загрузки", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Filters_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded)
            {
                ApplyFilters();
            }
        }

        private void ApplyFilters()
        {
            if (!CanManage)
            {
                ProductsList.ItemsSource = products;
                return;
            }

            var words = SearchBox.Text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            IEnumerable<Products> result = products.Where(p => MatchesSearch(p, words));

            if (SupplierBox.SelectedIndex > 0)
            {
                result = result.Where(p => p.Suppliers.SupplierName == (string)SupplierBox.SelectedItem);
            }

            switch (SortBox.SelectedIndex)
            {
                case 1:
                    result = result.OrderBy(p => p.FinalPrice);
                    break;
                case 2:
                    result = result.OrderByDescending(p => p.FinalPrice);
                    break;
                case 3:
                    result = result.OrderBy(p => p.StockQuantity);
                    break;
                case 4:
                    result = result.OrderByDescending(p => p.StockQuantity);
                    break;
            }

            ProductsList.ItemsSource = result.ToList();
        }

        private static bool MatchesSearch(Products product, string[] words)
        {
            // Слова из одного запроса могут встречаться в разных полях карточки.
            string text = string.Join(" ", product.Article, product.ProductName, product.Description,
                product.Categories.CategoryName, product.Manufacturers.ManufacturerName,
                product.Suppliers.SupplierName, product.Units.UnitName);
            return words.All(word => text.IndexOf(word, StringComparison.CurrentCultureIgnoreCase) >= 0);
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var product = ProductsList.SelectedItem as Products;
            if (product == null)
            {
                MessageBox.Show(this, "Выберите товар в каталоге.", "Редактирование",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            OpenEditor(product.ProductId);
        }

        private void Product_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (IsAdministrator && ProductsList.SelectedItem is Products product)
            {
                OpenEditor(product.ProductId);
            }
        }

        private void OpenEditor(int? productId)
        {
            if (!IsAdministrator)
            {
                return;
            }

            var editor = new ProductEditWindow(productId) { Owner = this };
            if (editor.ShowDialog() == true)
            {
                LoadProducts();
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!IsAdministrator || !(ProductsList.SelectedItem is Products selected))
            {
                return;
            }

            if (MessageBox.Show(this, "Удалить товар «" + selected.ProductName + "»?", "Удаление товара",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (var context = new ToyShopEntities())
                {
                    var product = context.Products.Find(selected.ProductId);
                    if (product != null)
                    {
                        if (context.OrderItems.Any(item => item.ProductId == product.ProductId))
                        {
                            MessageBox.Show(this, "Этот товар входит в заказ. Удаление недоступно.",
                                "Удаление товара", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        context.Products.Remove(product);
                        context.SaveChanges();
                    }
                }

                LoadProducts();
            }
            catch (Exception ex) when (ex is EntityException || ex is DbUpdateException)
            {
                MessageBox.Show(this, "Не удалось удалить товар. Обновите список и проверьте, есть ли товар в заказах.",
                    "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (CanManage)
            {
                new OrdersWindow(userName, IsAdministrator) { Owner = this }.ShowDialog();
            }
        }

        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
