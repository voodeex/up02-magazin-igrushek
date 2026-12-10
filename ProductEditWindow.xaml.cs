using Microsoft.Win32;
using System;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Toy
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? productId;
        private BitmapSource newPhoto;

        public ProductEditWindow(int? productId)
        {
            this.productId = productId;
            InitializeComponent();
            Title = productId.HasValue ? "Редактирование товара" : "Добавление товара";
            Loaded += (sender, args) => LoadForm();
        }

        private void LoadForm()
        {
            try
            {
                using (var context = new ToyShopEntities())
                {
                    CategoryBox.ItemsSource = context.Categories.OrderBy(p => p.CategoryName).ToList();
                    SupplierBox.ItemsSource = context.Suppliers.OrderBy(p => p.SupplierName).ToList();
                    ManufacturerBox.ItemsSource = context.Manufacturers.OrderBy(p => p.ManufacturerName).ToList();
                    UnitBox.ItemsSource = context.Units.OrderBy(p => p.UnitName).ToList();

                    var product = productId.HasValue ? context.Products.Find(productId.Value) : new Products();
                    if (product == null)
                    {
                        ShowError("Товар уже удалён. Вернитесь в каталог.");
                        Close();
                        return;
                    }

                    if (productId.HasValue)
                    {
                        ProductIdText.Text = "ID товара: " + product.ProductId;
                        ProductIdText.Visibility = Visibility.Visible;
                        ArticleBox.Text = product.Article;
                        ProductNameBox.Text = product.ProductName;
                        CategoryBox.SelectedValue = product.CategoryId;
                        DescriptionBox.Text = product.Description;
                        ManufacturerBox.Text = product.Manufacturers.ManufacturerName;
                        SupplierBox.SelectedValue = product.SupplierId;
                        UnitBox.Text = product.Units.UnitName;
                    }

                    PriceBox.Text = product.Price.ToString("0.##");
                    StockBox.Text = product.StockQuantity.ToString();
                    DiscountBox.Text = product.DiscountPercent.ToString("0.##");
                    if (File.Exists(product.PhotoPath))
                    {
                        PhotoPreview.Source = ReadPhoto(product.PhotoPath);
                    }
                }
            }
            catch (Exception ex) when (ex is EntityException || ex is IOException || ex is NotSupportedException)
            {
                ShowError("Не удалось открыть карточку. Проверьте подключение и доступность файлов.");
                Close();
            }
        }

        private void Photo_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Изображения (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (dialog.ShowDialog(this) != true)
            {
                return;
            }

            try
            {
                BitmapSource photo = ReadPhoto(dialog.FileName);
                double scale = Math.Min(1, Math.Min(300.0 / photo.PixelWidth, 200.0 / photo.PixelHeight));
                newPhoto = scale < 1 ? new TransformedBitmap(photo, new ScaleTransform(scale, scale)) : photo;
                PhotoPreview.Source = newPhoto;
            }
            catch (Exception ex) when (ex is IOException || ex is NotSupportedException || ex is UnauthorizedAccessException)
            {
                ShowError("Не удалось открыть изображение. Выберите исправный файл JPG или PNG.");
            }
        }

        private static BitmapImage ReadPhoto(string path)
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.UriSource = new Uri(path);
            image.EndInit();
            return image;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleBox.Text.Trim();
            string productName = ProductNameBox.Text.Trim();
            string manufacturer = ManufacturerBox.Text.Trim();
            string unit = UnitBox.Text.Trim();

            if (article == "" || productName == "" || manufacturer == "" || unit == "" ||
                !(CategoryBox.SelectedValue is int categoryId) || !(SupplierBox.SelectedValue is int supplierId))
            {
                ShowError("Укажите артикул, название, категорию, производителя, поставщика и единицу измерения.");
                return;
            }

            if (manufacturer.Length > 100 || unit.Length > 30 ||
                !decimal.TryParse(PriceBox.Text, out decimal price) || price < 0 || price > 9999999999.99m ||
                price != Math.Round(price, 2) ||
                !int.TryParse(StockBox.Text, out int stock) || stock < 0 ||
                !decimal.TryParse(DiscountBox.Text, out decimal discount) || discount < 0 ||
                discount > 100 || discount != Math.Round(discount, 2))
            {
                ShowError("Проверьте цену, остаток и скидку (от 0 до 100%). Цена и скидка допускают до двух знаков после запятой.");
                return;
            }

            string newPath = null;
            string oldPath = null;
            bool saved = false;
            try
            {
                using (var context = new ToyShopEntities())
                {
                    if (context.Products.Any(p => p.Article == article && p.ProductId != productId))
                    {
                        ShowError("Этот артикул уже используется. Введите другой.");
                        return;
                    }

                    var product = productId.HasValue ? context.Products.Find(productId.Value) : context.Products.Add(new Products());
                    if (product == null)
                    {
                        ShowError("Товар уже удалён. Вернитесь в каталог.");
                        return;
                    }

                    product.Article = article;
                    product.ProductName = productName;
                    product.CategoryId = categoryId;
                    product.Description = DescriptionBox.Text.Trim();
                    product.SupplierId = supplierId;
                    product.Manufacturers = context.Manufacturers.FirstOrDefault(p => p.ManufacturerName == manufacturer)
                        ?? context.Manufacturers.Add(new Manufacturers { ManufacturerName = manufacturer });
                    product.Units = context.Units.FirstOrDefault(p => p.UnitName == unit)
                        ?? context.Units.Add(new Units { UnitName = unit });
                    product.Price = price;
                    product.StockQuantity = stock;
                    product.DiscountPercent = discount;

                    if (newPhoto != null)
                    {
                        newPath = Path.Combine("images", Guid.NewGuid().ToString("N") + ".png");
                        var encoder = new PngBitmapEncoder();
                        encoder.Frames.Add(BitmapFrame.Create(newPhoto));
                        Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images"));

                        using (FileStream stream = File.Create(AbsolutePath(newPath)))
                        {
                            encoder.Save(stream);
                        }

                        oldPath = product.ImagePath;
                        product.ImagePath = newPath;
                    }

                    context.SaveChanges();
                    saved = true;

                    // Старое фото удаляем после сохранения нового пути, если файл больше не используется.
                    if (oldPath != null && !context.Products.Any(p => p.ImagePath == oldPath))
                    {
                        DeleteLocalPhoto(oldPath);
                    }
                }
            }
            catch (Exception ex) when (ex is EntityException || ex is DbUpdateException ||
                ex is IOException || ex is UnauthorizedAccessException || ex is NotSupportedException)
            {
                if (!saved)
                {
                    if (newPath != null)
                    {
                        try
                        {
                            DeleteLocalPhoto(newPath);
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }

                    ShowError("Не удалось сохранить товар. Проверьте данные, подключение и доступ к папке images.");
                    return;
                }

                MessageBox.Show(this, "Товар сохранён. Не удалось удалить прежнее фото.",
                    "Фотография товара", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            DialogResult = true;
        }

        private static string AbsolutePath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath));
        }

        private static void DeleteLocalPhoto(string path)
        {
            string fullPath = AbsolutePath(path);
            string images = AbsolutePath("images") + Path.DirectorySeparatorChar;
            if (fullPath.StartsWith(images, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(fullPath, AbsolutePath("images/picture.png"), StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(fullPath);
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
