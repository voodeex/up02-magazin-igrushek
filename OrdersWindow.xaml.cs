using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Toy
{
    public partial class OrdersWindow : Window
    {
        private readonly bool canEdit;

        public OrdersWindow(string userName, bool canEdit)
        {
            this.canEdit = canEdit;
            InitializeComponent();
            UserNameText.Text = userName;
            if (!canEdit)
            {
                ActionsPanel.Visibility = Visibility.Collapsed;
            }

            Loaded += OrdersWindow_Loaded;
        }

        private void OrdersWindow_Loaded(object sender, RoutedEventArgs e)
        {
            LoadOrders();
        }

        private void LoadOrders()
        {
            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    OrdersList.ItemsSource = context.Orders
                        .Include(o => o.OrderStatuses)
                        .Include(o => o.PickupPoints)
                        .Include("OrderItems.Products")
                        .OrderBy(o => o.OrderId)
                        .ToList();
                }
            }
            catch (Exception)
            {
                ShowError("Не удалось загрузить заказы. Проверьте подключение к базе ToyShop.");
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            OpenEditor(null);
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersList.SelectedItem is Orders order)
            {
                OpenEditor(order.OrderId);
            }
            else
            {
                MessageBox.Show(this, "Выберите заказ в списке.", Title,
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void Order_DoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (canEdit && OrdersList.SelectedItem is Orders order)
            {
                OpenEditor(order.OrderId);
            }
        }

        private void OpenEditor(int? orderId)
        {
            if (!canEdit)
            {
                return;
            }

            var editor = new OrderEditWindow(orderId) { Owner = this };
            if (editor.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (!canEdit)
            {
                return;
            }

            Orders selected = OrdersList.SelectedItem as Orders;
            if (selected == null)
            {
                MessageBox.Show(this, "Выберите заказ в списке.", Title, MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show(this, "Удалить заказ № " + selected.OrderId + "?", "Удаление заказа",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    Orders order = context.Orders.Find(selected.OrderId);
                    if (order != null)
                    {
                        context.Orders.Remove(order);
                        context.SaveChanges();
                    }
                }

                LoadOrders();
            }
            catch (Exception)
            {
                ShowError("Не удалось удалить заказ. Обновите список и повторите операцию.");
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
