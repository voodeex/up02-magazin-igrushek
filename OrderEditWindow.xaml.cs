using System;
using System.Collections.Generic;
using System.Data.Entity;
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

            if (orderId.HasValue)
            {
                Title = "Редактирование заказа № " + orderId;
            }
            else
            {
                Title = "Добавление заказа";
            }

            ItemsList.ItemsSource = items;
            Loaded += OrderEditWindow_Loaded;
        }

        private void OrderEditWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    StatusBox.ItemsSource = context.OrderStatuses.OrderBy(s => s.StatusName).ToList();
                    PickupBox.ItemsSource = context.PickupPoints.OrderBy(p => p.Address).ToList();
                    ProductBox.ItemsSource = context.Products.Include(p => p.Categories).OrderBy(p => p.Article).ToList();

                    if (orderId.HasValue)
                    {
                        Orders order = context.Orders.Include(o => o.OrderItems)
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

                        // EF связывает позиции с товарами, загруженными для списка артикулов.
                        items.AddRange(order.OrderItems);
                    }
                    else
                    {
                        OrderDateBox.SelectedDate = DateTime.Today;
                        DeliveryDateBox.SelectedDate = DateTime.Today;
                    }
                }

                ItemsList.Items.Refresh();
            }
            catch (Exception)
            {
                ShowError("Не удалось открыть заказ. Проверьте подключение к базе ToyShop.");
                Close();
            }
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            var product = ProductBox.SelectedItem as Products;
            if (product == null)
            {
                ShowError("Выберите артикул товара.");
                return;
            }

            if (!int.TryParse(QuantityBox.Text, out int quantity) || quantity <= 0)
            {
                ShowError("Укажите целое количество больше нуля.");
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
            var item = ItemsList.SelectedItem as OrderItems;
            if (item != null)
            {
                items.Remove(item);
                ItemsList.Items.Refresh();
            }
        }

        private void Item_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var item = ItemsList.SelectedItem as OrderItems;
            if (item != null)
            {
                ProductBox.SelectedItem = item.Products;
                QuantityBox.Text = item.Quantity.ToString();
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            DateTime? orderDate = OrderDateBox.SelectedDate;
            DateTime? deliveryDate = DeliveryDateBox.SelectedDate;

            if (StatusBox.SelectedItem == null)
            {
                ShowError("Выберите статус заказа.");
                return;
            }

            if (PickupBox.SelectedItem == null)
            {
                ShowError("Выберите пункт выдачи.");
                return;
            }

            if (!orderDate.HasValue)
            {
                ShowError("Укажите дату заказа.");
                return;
            }

            if (!deliveryDate.HasValue)
            {
                ShowError("Укажите дату выдачи.");
                return;
            }

            if (deliveryDate < orderDate)
            {
                ShowError("Дата выдачи не может быть раньше даты заказа.");
                return;
            }

            if (items.Count == 0)
            {
                ShowError("Добавьте хотя бы один товар в заказ.");
                return;
            }

            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    Orders order;
                    if (orderId.HasValue)
                    {
                        order = context.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.OrderId == orderId);
                    }
                    else
                    {
                        order = context.Orders.Add(new Orders());
                    }

                    if (order == null)
                    {
                        ShowError("Заказ уже удалён. Вернитесь к списку заказов.");
                        return;
                    }

                    order.OrderDate = orderDate;
                    order.DeliveryDate = deliveryDate.Value;
                    order.OrderStatusId = (byte)StatusBox.SelectedValue;
                    order.PickupPointId = (int)PickupBox.SelectedValue;

                    // Оставшиеся позиции обновляем без повторного добавления того же артикула.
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
            catch (Exception)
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