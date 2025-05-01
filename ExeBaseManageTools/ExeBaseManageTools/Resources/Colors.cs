using System.Collections.Generic;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;

namespace RevitOSA.ExeBaseManageTools.Resources
{
    public static class Colors
    {
        public static Brush AlternatingRowColor { get => new SolidColorBrush(Color.FromRgb(245, 245, 245)); } //White smoke
        public static Brush TextBlockForegroundInfoColor { get => new SolidColorBrush(Color.FromRgb(65, 105, 225)); } //Royal Blue
        public static Brush ComboBoxBackgroundDefaultColor { get => new SolidColorBrush(Color.FromRgb(247, 247, 247)); }
        public static Brush ComboBoxBorderDefaultColor { get => new SolidColorBrush(Color.FromRgb(204, 204, 204)); }
        public static Brush MaterailSelectedStateColor { get => new SolidColorBrush(Color.FromRgb(65, 105, 225)); } //Royal Blue
        public static Brush MaterailCheckedStateColor { get => new SolidColorBrush(Color.FromRgb(211, 211, 211)); } //Light Gray
        public static Brush MaterailChangedStateColor { get => new SolidColorBrush(Color.FromRgb(255,215,0)); } //Gold
        public static Brush MaterailAddedStateColor { get => new SolidColorBrush(Color.FromRgb(144, 238, 144)); } //Light Green
        public static Brush MaterailRemovedStateColor { get => new SolidColorBrush(Color.FromRgb(205, 92, 92)); } //Indian Red
        public static Brush MaterailToAddStateColor { get => new SolidColorBrush(Color.FromRgb(50, 205, 50)); } //Lime Green
        public static Brush MaterailToRemoveStateColor { get => new SolidColorBrush(Color.FromRgb(199, 21, 133)); } //Medium Violet Red
    }
}
