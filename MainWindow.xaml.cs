using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using GTASAE_Studio.Core;

namespace GTASAE_Studio;

public partial class MainWindow : Window
{
    private readonly AssetManager _assets = new();
    private string? _gameDirectory;

    public MainWindow()
    {
        InitializeComponent();
        BuildViewportScene();
        RefreshAssets();
    }

    private void BuildViewportScene()
    {
        var group = new Model3DGroup();
        group.Children.Add(new AmbientLight(Color.FromRgb(95, 100, 115)));
        group.Children.Add(new DirectionalLight(Colors.White, new Vector3D(-1, -2, -3)));
        group.Children.Add(new DirectionalLight(Color.FromRgb(100, 130, 180), new Vector3D(2, 1, 1)));

        var mesh = new MeshGeometry3D();
        var p = new[]
        {
            new Point3D(-1,-1,-1), new Point3D(1,-1,-1), new Point3D(1,1,-1), new Point3D(-1,1,-1),
            new Point3D(-1,-1,1), new Point3D(1,-1,1), new Point3D(1,1,1), new Point3D(-1,1,1)
        };
        foreach (var point in p) mesh.Positions.Add(point);
        int[] indices = { 0,2,1, 0,3,2, 4,5,6, 4,6,7, 0,1,5, 0,5,4, 2,3,7, 2,7,6, 1,2,6, 1,6,5, 3,0,4, 3,4,7 };
        foreach (var index in indices) mesh.TriangleIndices.Add(index);
        var material = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(75, 145, 190)));
        var model = new GeometryModel3D(mesh, material) { BackMaterial = material };
        group.Children.Add(model);
        SceneViewport.Children.Add(new ModelVisual3D { Content = group });

        var floorMesh = new MeshGeometry3D();
        floorMesh.Positions.Add(new Point3D(-20, -1.05, -20));
        floorMesh.Positions.Add(new Point3D(20, -1.05, -20));
        floorMesh.Positions.Add(new Point3D(20, -1.05, 20));
        floorMesh.Positions.Add(new Point3D(-20, -1.05, 20));
        floorMesh.TriangleIndices.Add(0); floorMesh.TriangleIndices.Add(1); floorMesh.TriangleIndices.Add(2);
        floorMesh.TriangleIndices.Add(0); floorMesh.TriangleIndices.Add(2); floorMesh.TriangleIndices.Add(3);
        var floorMaterial = new DiffuseMaterial(new SolidColorBrush(Color.FromRgb(43, 49, 60)));
        group.Children.Add(new GeometryModel3D(floorMesh, floorMaterial) { BackMaterial = floorMaterial });
    }

    private void LoadGame_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Select GTA San Andreas installation folder" };
        if (dialog.ShowDialog() != true) return;
        _gameDirectory = dialog.FolderName;
        var img = Path.Combine(_gameDirectory, "models", "gta3.img");
        StatusText.Text = File.Exists(img)
            ? $"GTA:SA folder loaded: {_gameDirectory}"
            : "Folder selected. models/gta3.img was not found; check the selected directory.";
    }

    private void ImportAsset_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import audio, texture or RenderWare asset",
            Filter = "Supported assets|*.mp3;*.wav;*.png;*.jpg;*.jpeg;*.dff;*.txd;*.col|All files|*.*",
            Multiselect = true
        };
        if (dialog.ShowDialog() != true) return;
        foreach (var file in dialog.FileNames)
        {
            try { _assets.Import(file); }
            catch (Exception ex) { MessageBox.Show($"Could not import {Path.GetFileName(file)}: {ex.Message}", "Import error", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        RefreshAssets();
        StatusText.Text = $"Imported {dialog.FileNames.Length} asset(s).";
    }

    private void RefreshAssets()
    {
        AssetList.ItemsSource = _assets.Items.Where(x => string.IsNullOrWhiteSpace(AssetSearch.Text) ||
            x.DisplayName.Contains(AssetSearch.Text, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    private void AssetSearch_TextChanged(object sender, TextChangedEventArgs e) => RefreshAssets();

    private void AssetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (AssetList.SelectedItem is not ImportedAsset asset) return;
        SelectedAssetText.Text = asset.DisplayName;
        SelectedIdText.Text = asset.Id;
        SelectedPathText.Text = asset.RelativePath;
    }

    private void ExportPawn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "gamemode.pwn", Filter = "Pawn source (*.pwn)|*.pwn" };
        if (dialog.ShowDialog() != true) return;
        File.WriteAllText(dialog.FileName, PawnExporter.Export(_assets.Items), new System.Text.UTF8Encoding(false));
        StatusText.Text = $"Pawn source exported: {dialog.FileName}";
    }

    private void Publish_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { FileName = "gtasa-update.zip", Filter = "ZIP package (*.zip)|*.zip" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var manifest = PublishManager.CreatePackage(_assets.ProjectRoot, dialog.FileName, "1.0.0", "Built from GTASAE Studio");
            StatusText.Text = $"Package created with {manifest.Files.Count} file(s).";
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Publish error", MessageBoxButton.OK, MessageBoxImage.Error); }
    }
}
