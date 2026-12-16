using Microsoft.Win32;
using System;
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

            if (productId.HasValue)
            {
                Title = "Редактирование товара";
            }
            else
            {
                Title = "Добавление товара";
            }

            Loaded += ProductEditWindow_Loaded;
        }

        private void ProductEditWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    CategoryBox.ItemsSource = context.Categories.OrderBy(p => p.CategoryName).ToList();
                    SupplierBox.ItemsSource = context.Suppliers.OrderBy(p => p.SupplierName).ToList();
                    ManufacturerBox.ItemsSource = context.Manufacturers.OrderBy(p => p.ManufacturerName).ToList();
                    UnitBox.ItemsSource = context.Units.OrderBy(p => p.UnitName).ToList();

                    Products product;
                    if (productId.HasValue)
                    {
                        product = context.Products.Find(productId.Value);
                    }
                    else
                    {
                        product = new Products();
                    }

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
            catch (Exception)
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

                if (scale < 1)
                {
                    newPhoto = new TransformedBitmap(photo, new ScaleTransform(scale, scale));
                }
                else
                {
                    newPhoto = photo;
                }

                PhotoPreview.Source = newPhoto;
            }
            catch (Exception)
            {
                ShowError("Не удалось открыть изображение. Выберите исправный файл JPG или PNG.");
            }
        }

        private BitmapSource ReadPhoto(string path)
        {
            // После чтения файл можно заменить или удалить.
            using (FileStream stream = File.OpenRead(path))
            {
                return new WriteableBitmap(BitmapFrame.Create(stream));
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string article = ArticleBox.Text.Trim();
            string productName = ProductNameBox.Text.Trim();
            string manufacturer = ManufacturerBox.Text.Trim();
            string unit = UnitBox.Text.Trim();

            if (article == "")
            {
                ShowError("Введите артикул товара.");
                return;
            }

            if (productName == "")
            {
                ShowError("Введите название товара.");
                return;
            }

            if (CategoryBox.SelectedItem == null)
            {
                ShowError("Выберите категорию товара.");
                return;
            }

            if (manufacturer == "")
            {
                ShowError("Укажите производителя.");
                return;
            }

            if (manufacturer.Length > 100)
            {
                ShowError("Сократите название производителя до 100 символов.");
                return;
            }

            if (SupplierBox.SelectedItem == null)
            {
                ShowError("Выберите поставщика.");
                return;
            }

            if (unit == "")
            {
                ShowError("Укажите единицу измерения.");
                return;
            }

            if (unit.Length > 30)
            {
                ShowError("Сократите единицу измерения до 30 символов.");
                return;
            }

            if (!decimal.TryParse(PriceBox.Text, out decimal price))
            {
                ShowError("Введите цену числом.");
                return;
            }

            if (price < 0)
            {
                ShowError("Цена не может быть отрицательной.");
                return;
            }

            if (price > 9999999999.99m)
            {
                ShowError("Введите цену не выше 9 999 999 999,99 ₽.");
                return;
            }

            if (price != Math.Round(price, 2))
            {
                ShowError("Укажите цену с точностью до копеек.");
                return;
            }

            if (!int.TryParse(StockBox.Text, out int stock))
            {
                ShowError("Введите остаток на складе целым числом.");
                return;
            }

            if (stock < 0)
            {
                ShowError("Остаток на складе не может быть отрицательным.");
                return;
            }

            if (!decimal.TryParse(DiscountBox.Text, out decimal discount))
            {
                ShowError("Введите скидку числом.");
                return;
            }

            if (discount < 0)
            {
                ShowError("Скидка не может быть отрицательной.");
                return;
            }

            if (discount > 100)
            {
                ShowError("Скидка не может превышать 100%.");
                return;
            }

            if (discount != Math.Round(discount, 2))
            {
                ShowError("Оставьте не более двух знаков после запятой в скидке.");
                return;
            }

            string newPath = null;
            string oldPath = null;

            try
            {
                using (ToyShopEntities context = new ToyShopEntities())
                {
                    if (context.Products.Any(p => p.Article == article && p.ProductId != productId))
                    {
                        ShowError("Этот артикул уже используется. Введите другой.");
                        return;
                    }

                    Products product;
                    if (productId.HasValue)
                    {
                        product = context.Products.Find(productId.Value);
                    }
                    else
                    {
                        product = context.Products.Add(new Products());
                    }

                    if (product == null)
                    {
                        ShowError("Товар уже удалён. Вернитесь в каталог.");
                        return;
                    }

                    product.Article = article;
                    product.ProductName = productName;
                    product.CategoryId = (int)CategoryBox.SelectedValue;
                    product.Description = DescriptionBox.Text.Trim();
                    product.SupplierId = (int)SupplierBox.SelectedValue;

                    var maker = context.Manufacturers.FirstOrDefault(m => m.ManufacturerName == manufacturer);
                    if (maker == null)
                    {
                        maker = new Manufacturers { ManufacturerName = manufacturer };
                    }
                    product.Manufacturers = maker;

                    var measure = context.Units.FirstOrDefault(u => u.UnitName == unit);
                    if (measure == null)
                    {
                        measure = new Units { UnitName = unit };
                    }
                    product.Units = measure;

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

                        // Одно фото может использоваться в нескольких карточках.
                        oldPath = product.ImagePath;
                        if (oldPath != null && context.Products.Any(p => p.ProductId != product.ProductId && p.ImagePath == oldPath))
                        {
                            oldPath = null;
                        }

                        product.ImagePath = newPath;
                    }

                    context.SaveChanges();
                }
            }
            catch (Exception)
            {
                ShowError("Не удалось сохранить товар. Проверьте данные, подключение и доступ к папке images.");
                if (newPath != null)
                {
                    DeleteLocalPhoto(newPath);
                }
                return;
            }

            // Удаляем прежнее фото только после сохранения нового пути в базе.
            if (oldPath != null)
            {
                DeleteLocalPhoto(oldPath);
            }

            DialogResult = true;
        }

        private static string AbsolutePath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath));
        }

        private void DeleteLocalPhoto(string path)
        {
            try
            {
                string fullPath = AbsolutePath(path);
                string images = AbsolutePath("images") + Path.DirectorySeparatorChar;
                if (fullPath.StartsWith(images, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(fullPath, AbsolutePath("images/picture.png"), StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(fullPath);
                }
            }
            catch (Exception)
            {
                ShowError("Не удалось удалить файл " + Path.GetFileName(path) + ". Проверьте доступ к папке images.");
            }
        }

        private void ShowError(string message)
        {
            MessageBox.Show(this, message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}