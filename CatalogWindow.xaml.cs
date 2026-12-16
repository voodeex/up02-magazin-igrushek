using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Toy
{
    public partial class CatalogWindow : Window
    {
        private string userName;
        private string roleCode;
        private List<Products> products = new List<Products>();

        private bool IsAdministrator
        {
            get { return roleCode == "admin"; }
        }

        private bool CanManage
        {
            get { return IsAdministrator || roleCode == "manager"; }
        }


        public CatalogWindow(string userName, string roleCode = null)
        {
            this.userName = userName;
            this.roleCode = roleCode;
            InitializeComponent();
            UserNameText.Text = userName;

            if (CanManage)
            {
                FilterPanel.Visibility = Visibility.Visible;
                ActionsPanel.Visibility = Visibility.Visible;
            }
            else
            {
                FilterPanel.Visibility = Visibility.Collapsed;
                ActionsPanel.Visibility = Visibility.Collapsed;
            }

            if (IsAdministrator)
            {
                AddButton.Visibility = Visibility.Visible;
                EditButton.Visibility = Visibility.Visible;
                DeleteButton.Visibility = Visibility.Visible;
            }
            else
            {
                AddButton.Visibility = Visibility.Collapsed;
                EditButton.Visibility = Visibility.Collapsed;
                DeleteButton.Visibility = Visibility.Collapsed;
            }

            Loaded += CatalogWindow_Loaded;
        }

        private void CatalogWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadProducts();
        }

        private void LoadProducts()
        {
            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    products = context.Products
                        .Include(p => p.Categories)
                        .Include(p => p.Manufacturers)
                        .Include(p => p.Suppliers)
                        .Include(p => p.Units)
                        .ToList();

                    if (CanManage)
                    {
                        string selected = SupplierBox.SelectedItem as string;
                        var suppliers = context.Suppliers.OrderBy(p => p.SupplierName).Select(p => p.SupplierName).ToList();
                        suppliers.Insert(0, "Все поставщики");
                        SupplierBox.ItemsSource = suppliers;

                        if (suppliers.Contains(selected))
                        {
                            SupplierBox.SelectedItem = selected;
                        }
                        else
                        {
                            SupplierBox.SelectedItem = suppliers[0];
                        }
                    }
                }

                ApplyFilters();
            }
            catch (Exception)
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

            string[] words = SearchBox.Text.ToLower().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            List<Products> result = new List<Products>();

            foreach (Products product in products)
            {
                if (SupplierBox.SelectedIndex > 0 && product.Suppliers.SupplierName != (string)SupplierBox.SelectedItem)
                {
                    continue;
                }

                if (MatchesSearch(product, words))
                {
                    result.Add(product);
                }
            }

            switch (SortBox.SelectedIndex)
            {
                case 1:
                    result = result.OrderBy(p => p.FinalPrice).ToList();
                    break;
                case 2:
                    result = result.OrderByDescending(p => p.FinalPrice).ToList();
                    break;
                case 3:
                    result = result.OrderBy(p => p.StockQuantity).ToList();
                    break;
                case 4:
                    result = result.OrderByDescending(p => p.StockQuantity).ToList();
                    break;
            }

            ProductsList.ItemsSource = result;
        }

        private static bool MatchesSearch(Products product, string[] words)
        {
            // Слова запроса могут встречаться в разных полях товара.
            string text = string.Join(" ",
                product.Article,
                product.ProductName,
                product.Description,
                product.Categories.CategoryName,
                product.Manufacturers.ManufacturerName,
                product.Suppliers.SupplierName,
                product.Units.UnitName).ToLower();

            foreach (string word in words)
            {
                if (!text.Contains(word))
                {
                    return false;
                }
            }

            return true;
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
            if (!IsAdministrator)
            {
                return;
            }

            Products selected = ProductsList.SelectedItem as Products;
            if (selected == null)
            {
                MessageBox.Show(this, "Выберите товар в каталоге.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show(this, "Удалить товар «" + selected.ProductName + "»?", "Удаление товара",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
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
            catch (Exception)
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