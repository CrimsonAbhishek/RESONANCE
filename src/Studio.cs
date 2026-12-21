public partial class Player
{
    void Presets()
    {
        var group = new WrapPanel { Margin = new(0, 8, 0, 0) };
        for (int i = 0; i < Preferences.Looks.Length; i++)
        {
            int index = i;
            var pick = TextButton(Preferences.Looks[i], () => { p.SetLook(index); Apply(); RenderSettings(); });
            pick.Margin = new(0, 0, 7, 7); pick.Height = 36; pick.Background = Panel; pick.Padding = new(8, 5, 8, 5);
            group.Children.Add(pick);
        }
        page.Children.Add(group); CanvasPanel();
    }
    void CanvasPanel()
    {
        var holder = new Grid { Height = 153, Margin = new(0, 10, 0, 16), Background = Panel };
        canvasPreview = new LivingCanvas(); holder.Children.Add(canvasPreview);
        artPreview = new Image { Source = activeArt, MaxHeight = 112, MaxWidth = 148, Stretch = Stretch.Uniform, Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 19, Opacity = .48, ShadowDepth = 5 } };
        holder.Children.Add(artPreview);
        page.Children.Add(holder);
    }
}
