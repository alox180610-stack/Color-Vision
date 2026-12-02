using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using TacticalColor.Core;
using TacticalColor.Services;
using TacticalColor.ViewModels;

namespace TacticalColor.Views
{
    public partial class CrosshairPage : UserControl
    {
        /// <summary>Une vignette de préréglage : son cadre, son dessin et le préréglage associé.</summary>
        sealed class Tile
        {
            public Border Frame = null!;
            public Canvas Art = null!;
            public ScaleTransform Scale = null!;
            public CrosshairPreset Preset = null!;
        }

        readonly List<Tile> _tiles = new();
        CrosshairSettings? _watched;
        bool _presetsHooked;
        bool _rebuildQueued;

        public CrosshairPage()
        {
            InitializeComponent();
            Loaded += (_, _) => Hook();
            SizeChanged += (_, _) => Redraw();
            IsVisibleChanged += (_, _) => Redraw();
        }

        /// <summary>S'abonne aux réglages du viseur pour tout redessiner à chaque changement.</summary>
        void Hook()
        {
            if (DataContext is not MainViewModel vm) return;
            if (!ReferenceEquals(_watched, vm.Crosshair))
            {
                if (_watched != null) _watched.Changed -= Redraw;
                _watched = vm.Crosshair;
                _watched.Changed += Redraw;
            }
            if (!_presetsHooked)
            {
                // La liste est reconstruite quand la langue change : les vignettes suivent.
                vm.CrosshairPresets.CollectionChanged += (_, _) => QueueRebuild();
                _presetsHooked = true;
            }

            BuildTiles(vm);
            Redraw();
        }

        /// <summary>Reconstruit les vignettes une seule fois, même si la liste change dix fois d'affilée.</summary>
        void QueueRebuild()
        {
            if (_rebuildQueued) return;
            _rebuildQueued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                _rebuildQueued = false;
                if (DataContext is MainViewModel vm) { BuildTiles(vm); Redraw(); }
            }));
        }

        // ------------------------------------------------------------ vignettes
        void BuildTiles(MainViewModel vm)
        {
            PresetGrid.Children.Clear();
            _tiles.Clear();

            var panel = TryFindResource("Panel2Brush") as Brush ?? Brushes.Transparent;
            var inner = TryFindResource("BgBrush") as Brush ?? Brushes.Black;
            var text = TryFindResource("TextBrush") as Brush ?? Brushes.White;
            var muted = TryFindResource("MutedBrush") as Brush ?? Brushes.Gray;

            foreach (var preset in vm.CrosshairPresets)
            {
                var art = new Canvas { Height = 48, IsHitTestVisible = false, RenderTransformOrigin = new Point(0, 0) };
                var scale = new ScaleTransform(1, 1);
                art.RenderTransform = scale;

                var box = new Border
                {
                    Background = inner,
                    CornerRadius = new CornerRadius(7),
                    Child = art,
                    ClipToBounds = true,
                    Margin = new Thickness(0, 0, 0, 7)
                };

                var stack = new StackPanel();
                stack.Children.Add(box);
                stack.Children.Add(new TextBlock
                {
                    Text = preset.Name,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = text,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                stack.Children.Add(new TextBlock
                {
                    Text = preset.Subtitle,
                    FontSize = 9.5,
                    Foreground = muted,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 1, 0, 0),
                    TextTrimming = TextTrimming.CharacterEllipsis
                });

                var frame = new Border
                {
                    Child = stack,
                    Background = panel,
                    CornerRadius = new CornerRadius(10),
                    BorderThickness = new Thickness(1),
                    Padding = new Thickness(6, 7, 6, 8),
                    Margin = new Thickness(0, 0, 7, 7),
                    Cursor = Cursors.Hand,
                    Tag = preset,
                    ToolTip = preset.Name
                };
                frame.MouseLeftButtonDown += Preset_Click;

                PresetGrid.Children.Add(frame);
                _tiles.Add(new Tile { Frame = frame, Art = art, Scale = scale, Preset = preset });
            }
        }

        void Preset_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement fe || fe.Tag is not CrosshairPreset preset) return;
            if (DataContext is MainViewModel vm && vm.ApplyCrosshairPresetCommand.CanExecute(preset))
                vm.ApplyCrosshairPresetCommand.Execute(preset);
        }

        // ------------------------------------------------------------ dessin
        /// <summary>Redessine l'aperçu et les vignettes. Ne fait rien si la page est masquée.</summary>
        void Redraw()
        {
            if (!IsVisible) return;
            DrawPreview();
            DrawTiles();
        }

        void DrawPreview()
        {
            if (_watched == null || PreviewHost == null) return;

            double scale = CrosshairPainter.DeviceScale(this);
            PreviewScale.ScaleX = 1.0 / scale;
            PreviewScale.ScaleY = 1.0 / scale;

            double w = PreviewHost.ActualWidth * scale;
            double h = PreviewHost.ActualHeight * scale;
            if (w < 2 || h < 2) return;

            CrosshairPainter.Paint(PreviewHost, _watched, w / 2, h / 2);
        }

        void DrawTiles()
        {
            if (_watched == null || _tiles.Count == 0) return;

            var accent = TryFindResource("AccentBrush") as Brush ?? Brushes.Aqua;
            var idle = TryFindResource("BorderBrush2") as Brush ?? Brushes.DimGray;
            double scale = CrosshairPainter.DeviceScale(this);

            foreach (var t in _tiles)
            {
                bool active = t.Preset.Matches(_watched);
                t.Frame.BorderBrush = active ? accent : idle;
                t.Frame.BorderThickness = new Thickness(active ? 2 : 1);

                t.Scale.ScaleX = 1.0 / scale;
                t.Scale.ScaleY = 1.0 / scale;

                double w = t.Art.ActualWidth * scale;
                double h = t.Art.ActualHeight * scale;
                if (w < 2 || h < 2) continue;

                CrosshairPainter.Paint(t.Art, t.Preset.ToSettings(), w / 2, h / 2);
            }
        }

        /// <summary>Pastille de couleur : la valeur est portée par le Tag du carré cliqué.</summary>
        void Swatch_Click(object sender, MouseButtonEventArgs e)
        {
            if (_watched == null) return;
            if (sender is FrameworkElement fe && fe.Tag is string hex) _watched.Colour = hex;
        }
    }
}
