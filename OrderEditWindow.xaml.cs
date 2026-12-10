using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Toy
{
    public partial class OrderEditWindow : Window
    {
        private readonly int? orderId;
        private readonly List<OrderItems> items = new List<OrderItems>();

        public OrderEditWindow(int? orderId)
        {
            this.orderId = orderId;
            InitializeComponent();
            Title = orderId.HasValue ? "Редактирование заказа № " + orderId : "Добавление заказа";
            ItemsList.ItemsSource = items;
            Loaded += (sender, args) => LoadForm();
        }

        private void LoadForm()
        {
            try
            {
                using (var context = new ToyShopEntities())
                {
                    StatusBox.ItemsSource = context.OrderStatuses.OrderBy(s => s.StatusName).ToList();
                    PickupBox.ItemsSource = context.PickupPoints.OrderBy(p => p.Address).ToList();
                    var products = context.Products.Include(p => p.Categories).AsNoTracking().OrderBy(p => p.Article).ToList();
                    ProductBox.ItemsSource = products;

                    if (orderId.HasValue)
                    {
                        Orders order = context.Orders.Include(o => o.OrderItems).AsNoTracking()
                            .FirstOrDefault(o => o.OrderId == orderId);
                        if (order == null)
                        {
                            ShowError("Заказ уже удалён. Вернитесь к списку заказов.");
                            Close();
                            return;
                        }

                        StatusBox.SelectedValue = order.OrderStatusId;
                        PickupBox.SelectedValue = order.PickupPointId;
                        OrderDateBox.SelectedDate = order.OrderDate;
                        DeliveryDateBox.SelectedDate = order.DeliveryDate;
                        foreach (var item in order.OrderItems)
                        {
                            item.Products = products.Single(p => p.ProductId == item.ProductId);
                            items.Add(item);
                        }
                    }
                    else
                    {
                        OrderDateBox.SelectedDate = DateTime.Today;
                        DeliveryDateBox.SelectedDate = DateTime.Today;
                    }
                }

                ItemsList.Items.Refresh();
            }
            catch (EntityException)
            {
                ShowError("Не удалось открыть заказ. Проверьте подключение к базе ToyShop.");
                Close();
            }
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            if (!(ProductBox.SelectedItem is Products product) ||
                !int.TryParse(QuantityBox.Text, out int quantity) || quantity <= 0)
            {
                ShowError("Выберите артикул и укажите целое количество больше нуля.");
                return;
            }

            var item = items.FirstOrDefault(p => p.ProductId == product.ProductId);
            if (item == null)
            {
                items.Add(new OrderItems { ProductId = product.ProductId, Products = product, Quantity = quantity });
            }
            else
            {
                item.Quantity = quantity;
            }

            ItemsList.Items.Refresh();
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (ItemsList.SelectedItem is OrderItems item)
            {
                items.Remove(item);
                ItemsList.Items.Refresh();
            }
        }

        private void Item_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ItemsList.SelectedItem is OrderItems item)
            {
                ProductBox.SelectedItem = item.Products;
                QuantityBox.Text = item.Quantity.ToString();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            DateTime? orderDate = OrderDateBox.SelectedDate;
            DateTime? deliveryDate = DeliveryDateBox.SelectedDate;
            if (!(StatusBox.SelectedValue is byte statusId) || !(PickupBox.SelectedValue is int pickupId) ||
                !orderDate.HasValue || !deliveryDate.HasValue || deliveryDate < orderDate || items.Count == 0)
            {
                ShowError("Выберите статус, пункт выдачи и товары. Дата выдачи должна быть не раньше даты заказа.");
                return;
            }

            try
            {
                using (var context = new ToyShopEntities())
                {
                    Orders order = orderId.HasValue
                        ? context.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.OrderId == orderId)
                        : context.Orders.Add(new Orders());

                    if (order == null)
                    {
                        ShowError("Заказ уже удалён. Вернитесь к списку заказов.");
                        return;
                    }

                    order.OrderDate = orderDate;
                    order.DeliveryDate = deliveryDate.Value;
                    order.OrderStatusId = statusId;
                    order.PickupPointId = pickupId;

                    // Обновляем существующие позиции по составному ключу и удаляем только исключённые товары.
                    foreach (var oldItem in order.OrderItems.ToList())
                    {
                        if (!items.Any(i => i.ProductId == oldItem.ProductId))
                        {
                            context.OrderItems.Remove(oldItem);
                        }
                    }

                    foreach (var item in items)
                    {
                        var existing = order.OrderItems.FirstOrDefault(i => i.ProductId == item.ProductId);
                        if (existing == null)
                        {
                            order.OrderItems.Add(new OrderItems { ProductId = item.ProductId, Quantity = item.Quantity });
                        }
                        else
                        {
                            existing.Quantity = item.Quantity;
                        }
                    }

                    context.SaveChanges();
                }

                DialogResult = true;
            }
            catch (Exception ex) when (ex is EntityException || ex is DbUpdateException)
            {
                ShowError("Не удалось сохранить заказ. Проверьте подключение и доступность выбранных товаров.");
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
