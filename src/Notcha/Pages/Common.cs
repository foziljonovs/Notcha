using System.Globalization;
using System.Windows.Data;

namespace Notcha.Pages
{
    public interface IPage
    {
        void Shown() { }
        void Hidden() { }
        /// <summary>Panel ochiq paytda har yarim soniyada.</summary>
        void Tick() { }
        void FocusInput() { }
    }
}

namespace Notcha.UI
{
    public sealed class FirstLine : IValueConverter
    {
        public static readonly FirstLine I = new();
        public object Convert(object v, Type t, object p, CultureInfo c) => (v as string)?.Trim().Split('\n')[0].Trim() is { Length: > 0 } s ? s : "…";
        public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotSupportedException();
    }
}
