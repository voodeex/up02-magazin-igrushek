using System;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Toy
{
    public partial class Products
    {
        public string ProductTitle
        {
            get
            {
                return Categories.CategoryName + " | " + ProductName;
            }
        }

        public decimal FinalPrice
        {
            get
            {
                return Math.Round(Price * (100 - DiscountPercent) / 100, 2, MidpointRounding.AwayFromZero);
            }
        }

        public Visibility DiscountVisibility
        {
            get
            {
                if (DiscountPercent > 0)
                {
                    return Visibility.Visible;
                }

                return Visibility.Collapsed;
            }
        }

        public Brush CardBackground
        {
            get
            {
                if (StockQuantity == 0)
                {
                    return Brushes.LightBlue;
                }

                if (DiscountPercent > 17)
                {
                    return (Brush)Application.Current.FindResource("DiscountBackground");
                }

                return (Brush)Application.Current.FindResource("MainBackground");
            }
        }

        public string PhotoPath
        {
            get
            {
                string folder = AppDomain.CurrentDomain.BaseDirectory;

                if (!string.IsNullOrWhiteSpace(ImagePath))
                {
                    string path = Path.Combine(folder, ImagePath);

                    if (File.Exists(path))
                    {
                        return path;
                    }
                }

                return Path.Combine(folder, "images", "picture.png");
            }
        }
    }
}