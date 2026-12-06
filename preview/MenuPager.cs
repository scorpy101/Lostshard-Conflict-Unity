using System.Windows;
using System.Windows.Controls;

namespace Lostshard.Preview;

internal sealed partial class Preview
{
    private sealed class MenuPager : StackPanel
    {
        private readonly Button previous = GameButton("‹");
        private readonly Button next = GameButton("›");
        private readonly TextBlock count = Label("", 12, "#C3CFD8");
        private int page;
        private int pages = 1;
        public int Page => page;
        public event Action? PageChanged;

        public MenuPager(string label, int initialPage = 0)
        {
            page = initialPage;
            Orientation = Orientation.Horizontal;
            HorizontalAlignment = HorizontalAlignment.Right;
            count.VerticalAlignment = VerticalAlignment.Center;
            count.Margin = new Thickness(6, 0, 10, 0);
            System.Windows.Automation.AutomationProperties.SetName(previous, $"Previous {label} page");
            System.Windows.Automation.AutomationProperties.SetName(next, $"Next {label} page");
            previous.MinHeight = next.MinHeight = 25;
            previous.Margin = next.Margin = new Thickness(0);
            previous.Click += (_, _) => Move(-1);
            next.Click += (_, _) => Move(1);
            Children.Add(previous);
            Children.Add(count);
            Children.Add(next);
            void Move(int change)
            {
                page = Math.Clamp(page + change, 0, pages - 1);
                PageChanged?.Invoke();
            }
        }

        public int Start(int total, int pageSize, bool reset = false)
        {
            pages = Math.Max(1, (total + pageSize - 1) / pageSize);
            page = reset ? 0 : Math.Min(page, pages - 1);
            count.Text = $"{page + 1} / {pages}";
            previous.IsEnabled = page > 0;
            next.IsEnabled = page < pages - 1;
            Visibility = pages > 1 ? Visibility.Visible : Visibility.Collapsed;
            return page * pageSize;
        }
    }
}
