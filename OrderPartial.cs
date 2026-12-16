using System.Collections.Generic;
using System.Linq;

namespace Toy
{
    public partial class Orders
    {
        public string OrderArticles
        {
            get
            {
                List<string> articles = new List<string>();

                foreach (OrderItems item in OrderItems.OrderBy(i => i.ProductId))
                {
                    articles.Add(item.Products.Article + " × " + item.Quantity);
                }

                return string.Join(", ", articles);
            }
        }

        public string OrderDateText
        {
            get
            {
                if (OrderDate.HasValue)
                {
                    return OrderDate.Value.ToString("dd.MM.yyyy");
                }

                return "Не указана";
            }
        }
    }
}
