using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Storage.Pickers;
using galia.Rendering;
using galia.Models;
using System;
using System.Collections.Generic;

namespace galia
{
    public sealed partial class MainWindow : Window
    {
        private Renderer3D renderer;
        private Model3D currentModel;

        public MainWindow()
        {
            InitializeComponent();
            InitializeRenderer();
        }

        private void InitializeRenderer()
        {
            renderer = new Renderer3D(RenderCanvas);
        }

        private async void OnOpenFile(object sender, RoutedEventArgs e)
        {
            var filePicker = new FileOpenPicker();
            filePicker.FileTypeFilter.Add(".obj");
            filePicker.FileTypeFilter.Add(".fbx");

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(filePicker, hwnd);

            var file = await filePicker.PickSingleFileAsync();
            if (file != null)
            {
                try
                {
                    currentModel = await ModelLoader.LoadAsync(file);
                    if (currentModel != null)
                    {
                        renderer.LoadModel(currentModel);
                        UpdateModelInfo();
                    }
                }
                catch (Exception ex)
                {
                    var dialog = new ContentDialog
                    {
                        Title = "Error al cargar archivo",
                        Content = ex.Message,
                        CloseButtonText = "Aceptar",
                        XamlRoot = this.Content.XamlRoot
                    };
                    await dialog.ShowAsync();
                }
            }
        }

        private async void OnSaveFile(object sender, RoutedEventArgs e)
        {
            if (currentModel == null)
            {
                var dialog = new ContentDialog
                {
                    Title = "Aviso",
                    Content = "No hay modelo cargado",
                    CloseButtonText = "Aceptar",
                    XamlRoot = this.Content.XamlRoot
                };
                await dialog.ShowAsync();
                return;
            }

            var filePicker = new FileSavePicker();
            filePicker.FileTypeChoices.Add("Archivo OBJ", new List<string> { ".obj" });
            filePicker.SuggestedFileName = "modelo";

            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(filePicker, hwnd);

            var file = await filePicker.PickSaveFileAsync();
            if (file != null)
            {
                try
                {
                    await ModelLoader.SaveAsync(currentModel, file);
                }
                catch (Exception ex)
                {
                    var dialog = new ContentDialog
                    {
                        Title = "Error",
                        Content = $"Error al guardar archivo: {ex.Message}",
                        CloseButtonText = "Aceptar",
                        XamlRoot = this.Content.XamlRoot
                    };
                    await dialog.ShowAsync();
                }
            }
        }

        private void OnUndo(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.Undo();
                UpdateModelInfo();
                renderer.Render();
            }
        }

        private void OnRedo(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.Redo();
                UpdateModelInfo();
                renderer.Render();
            }
        }

        private async void OnShowProperties(object sender, RoutedEventArgs e)
        {
            var dialog = new ContentDialog
            {
                Title = "Propiedades",
                Content = "Panel de propiedades detalladas",
                CloseButtonText = "Cerrar",
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void OnShowLighting(object sender, RoutedEventArgs e)
        {
            var dialog = new ContentDialog
            {
                Title = "Iluminacion",
                Content = "Configuracion de luces y materiales",
                CloseButtonText = "Cerrar",
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private async void OnShowAbout(object sender, RoutedEventArgs e)
        {
            var dialog = new ContentDialog
            {
                Title = "Acerca de",
                Content = "Visualizador 3D\nVersion 1.0\nSoporta formatos OBJ y FBX",
                CloseButtonText = "Aceptar",
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }

        private void OnResetView(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.ResetView();
                renderer.Render();
            }
        }

        private void OnFitView(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.FitToView();
                renderer.Render();
            }
        }

        private void OnToggleWireframe(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.ToggleWireframe();
            }
        }

        private void OnToggleShading(object sender, RoutedEventArgs e)
        {
            if (renderer != null)
            {
                renderer.ToggleLighting();
            }
        }

        private void UpdateModelInfo()
        {
            if (currentModel == null)
            {
                ObjectNameBox.Text = "Ninguno";
                TriangleCountBlock.Text = "Triangulos: 0";
                VertexCountBlock.Text = "Vertices: 0";
                FileInfoBlock.Text = "Archivo: ninguno";
                return;
            }

            ObjectNameBox.Text = currentModel.Name ?? "Modelo 3D";
            TriangleCountBlock.Text = $"Triangulos: {currentModel.Triangles.Count}";
            VertexCountBlock.Text = $"Vertices: {currentModel.Vertices.Count}";
            FileInfoBlock.Text = $"Archivo: {currentModel.FilePath}";

            var transform = renderer.GetTransform();
            PosXBox.Text = transform.Position.X.ToString("F2");
            PosYBox.Text = transform.Position.Y.ToString("F2");
            PosZBox.Text = transform.Position.Z.ToString("F2");

            RotXBox.Text = (transform.Rotation.X * 57.3f).ToString("F1");
            RotYBox.Text = (transform.Rotation.Y * 57.3f).ToString("F1");
            RotZBox.Text = (transform.Rotation.Z * 57.3f).ToString("F1");

            ScaleBox.Text = transform.Scale.X.ToString("F2");
            ScaleSlider.Value = transform.Scale.X;
        }

        private void ScaleSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
        {
            if (currentModel != null && renderer != null)
            {
                var scale = (float)e.NewValue;
                renderer.SetScale(scale);
                ScaleBox.Text = scale.ToString("F2");
            }
        }
    }
}

