using System.Linq;

namespace Toy
{
    public partial class Orders
    {
        public string OrderArticles => string.Join(", ", OrderItems.OrderBy(item => item.ProductId)
            .Select(item => item.Products.Article + " × " + item.Quantity));

        public string OrderDateText => OrderDate.HasValue ? OrderDate.Value.ToString("dd.MM.yyyy") : "Не указана";
    }
}
