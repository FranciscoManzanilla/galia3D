using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI;
using galia.Models;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Windows.UI;
using Windows.Storage.Streams;
using Windows.Graphics.Imaging;
using Vec3 = System.Numerics.Vector3;

namespace galia.Rendering
{
    public class Renderer3D
    {
        private readonly Canvas canvas;
        private Model3D currentModel;
        private Models.Transform cameraTransform;
        private bool wireframeMode = false;
        private bool lightingEnabled = true;
        private Stack<Models.Transform> undoStack = new();
        private Stack<Models.Transform> redoStack = new();

        private CancellationTokenSource renderCts;
        private Task renderTask;
        private bool isRendering = false;
        private readonly object renderLock = new object();
        private readonly object updateLock = new object();
        private readonly object sizelock = new object();

        private float cameraDistance = 30f;
        private float cameraRotationX = 0f;
        private float cameraRotationY = 0f;

        private double cachedCanvasWidth = 1280;
        private double cachedCanvasHeight = 720;
        private bool isDragging = false;
        private double lastMouseX = 0;
        private double lastMouseY = 0;

        private byte[] frameBuffer;
        private WriteableBitmap frameImage;
        private List<(Vector2, Vector2, Vector2, bool)> cachedTriangles = new();
        private bool needsRedraw = true;
        private bool hasPendingUpdate = false;

        public Renderer3D(Canvas renderCanvas)
        {
            canvas = renderCanvas;
            currentModel = new Model3D();
            cameraTransform = new Models.Transform();

            renderCts = new CancellationTokenSource();

            SetupMouseEvents();
            SetupCanvasSizeTracking();
            StartRenderLoop();
        }

        private void SetupCanvasSizeTracking()
        {
            canvas.SizeChanged += (s, e) =>
            {
                lock (sizelock)
                {
                    cachedCanvasWidth = Math.Max(canvas.ActualWidth, 800);
                    cachedCanvasHeight = Math.Max(canvas.ActualHeight, 600);
                    needsRedraw = true;
                }
            };

            lock (sizelock)
            {
                cachedCanvasWidth = Math.Max(canvas.ActualWidth, 800);
                cachedCanvasHeight = Math.Max(canvas.ActualHeight, 600);
            }
        }

        private void SetupMouseEvents()
        {
            canvas.PointerPressed += Canvas_PointerPressed;
            canvas.PointerMoved += Canvas_PointerMoved;
            canvas.PointerReleased += Canvas_PointerReleased;
            canvas.PointerWheelChanged += Canvas_PointerWheelChanged;
        }

        private void Canvas_PointerPressed(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            isDragging = true;
            var point = e.GetCurrentPoint(canvas);
            lastMouseX = point.Position.X;
            lastMouseY = point.Position.Y;
            e.Handled = true;
        }

        private void Canvas_PointerMoved(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            if (!isDragging) return;

            var point = e.GetCurrentPoint(canvas);
            double deltaX = point.Position.X - lastMouseX;
            double deltaY = point.Position.Y - lastMouseY;

            lastMouseX = point.Position.X;
            lastMouseY = point.Position.Y;

            cameraRotationY += (float)deltaX * 0.01f;
            cameraRotationX += (float)deltaY * 0.01f;

            cameraRotationX = Math.Clamp(cameraRotationX, -MathF.PI / 2, MathF.PI / 2);

            needsRedraw = true;
            e.Handled = true;
        }

        private void Canvas_PointerReleased(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            isDragging = false;
            e.Handled = true;
        }

        private void Canvas_PointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
        {
            var point = e.GetCurrentPoint(canvas);
            float delta = point.Properties.MouseWheelDelta > 0 ? 0.9f : 1.1f;
            cameraDistance *= delta;
            cameraDistance = Math.Clamp(cameraDistance, 1f, 1000f);

            needsRedraw = true;
            e.Handled = true;
        }

        private void StartRenderLoop()
        {
            renderTask = Task.Run(async () =>
            {
                while (!renderCts.Token.IsCancellationRequested)
                {
                    try
                    {
                        if (needsRedraw && currentModel?.Vertices.Count > 0)
                        {
                            RenderFrame();
                            needsRedraw = false;
                        }

                        if (hasPendingUpdate)
                        {
                            FlushUpdates();
                        }

                        await Task.Delay(16, renderCts.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error en render loop: {ex.Message}");
                    }
                }
            }, renderCts.Token);
        }

        public void LoadModel(Model3D model)
        {
            lock (renderLock)
            {
                currentModel = model;
                SaveTransformState();
                ResetView();
                needsRedraw = true;
            }
        }

        public void ResetView()
        {
            if (currentModel == null || currentModel.Vertices.Count == 0)
                return;

            var center = CalculateCenter();
            var bounds = CalculateBounds();

            cameraTransform.Position = new Models.Vector3(center.X, center.Y, center.Z);
            cameraTransform.Rotation = new Models.Vector3(0, 0, 0);

            cameraDistance = bounds * 3;
            cameraRotationX = 0.5f;
            cameraRotationY = 0.5f;

            needsRedraw = true;
        }

        public void FitToView()
        {
            ResetView();
        }

        public void ToggleWireframe()
        {
            wireframeMode = !wireframeMode;
            SaveTransformState();
            needsRedraw = true;
        }

        public void ToggleLighting()
        {
            lightingEnabled = !lightingEnabled;
            SaveTransformState();
            needsRedraw = true;
        }

        public void Undo()
        {
            lock (renderLock)
            {
                if (undoStack.Count > 0)
                {
                    redoStack.Push(new Models.Transform
                    {
                        Position = currentModel.Transform.Position,
                        Rotation = currentModel.Transform.Rotation,
                        Scale = currentModel.Transform.Scale
                    });
                    var previousState = undoStack.Pop();
                    currentModel.Transform.Position = previousState.Position;
                    currentModel.Transform.Rotation = previousState.Rotation;
                    currentModel.Transform.Scale = previousState.Scale;
                    needsRedraw = true;
                }
            }
        }

        public void Redo()
        {
            lock (renderLock)
            {
                if (redoStack.Count > 0)
                {
                    SaveTransformState();
                    var nextState = redoStack.Pop();
                    currentModel.Transform.Position = nextState.Position;
                    currentModel.Transform.Rotation = nextState.Rotation;
                    currentModel.Transform.Scale = nextState.Scale;
                    needsRedraw = true;
                }
            }
        }

        public void SetScale(float scale)
        {
            lock (renderLock)
            {
                SaveTransformState();
                currentModel.Transform.Scale = new Models.Vector3(scale, scale, scale);
                needsRedraw = true;
            }
        }

        public Models.Transform GetTransform()
        {
            lock (renderLock)
            {
                return currentModel?.Transform ?? new Models.Transform();
            }
        }

        public void Render()
        {
            needsRedraw = true;
        }

        private void RenderFrame()
        {
            if (isRendering || currentModel?.Vertices.Count == 0)
                return;

            lock (renderLock)
            {
                isRendering = true;
                try
                {
                    double canvasWidth;
                    double canvasHeight;

                    lock (sizelock)
                    {
                        canvasWidth = cachedCanvasWidth;
                        canvasHeight = cachedCanvasHeight;
                    }

                    if (canvasWidth <= 0 || canvasHeight <= 0)
                        return;

                    var projection = CreateProjectionMatrix(canvasWidth, canvasHeight);
                    var view = CreateViewMatrix();
                    var world = CreateWorldMatrix();

                    lock (updateLock)
                    {
                        cachedTriangles.Clear();

                        foreach (var triangle in currentModel.Triangles)
                        {
                            if (triangle.V1 < 0 || triangle.V1 >= currentModel.Vertices.Count ||
                                triangle.V2 < 0 || triangle.V2 >= currentModel.Vertices.Count ||
                                triangle.V3 < 0 || triangle.V3 >= currentModel.Vertices.Count)
                                continue;

                            var p1 = Project(currentModel.Vertices[triangle.V1], world, view, projection, canvasWidth, canvasHeight);
                            var p2 = Project(currentModel.Vertices[triangle.V2], world, view, projection, canvasWidth, canvasHeight);
                            var p3 = Project(currentModel.Vertices[triangle.V3], world, view, projection, canvasWidth, canvasHeight);

                            if (!IsOffscreen(p1, p2, p3, canvasWidth, canvasHeight))
                            {
                                cachedTriangles.Add((p1, p2, p3, wireframeMode));
                            }
                        }

                        hasPendingUpdate = true;
                    }
                }
                finally
                {
                    isRendering = false;
                }
            }
        }

        private void FlushUpdates()
        {
            lock (updateLock)
            {
                if (!hasPendingUpdate)
                    return;

                hasPendingUpdate = false;
            }

            try
            {
                if (canvas?.DispatcherQueue != null)
                {
                    canvas.DispatcherQueue.TryEnqueue(() =>
                    {
                        try
                        {
                            UpdateCanvasUI();
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error actualizando canvas: {ex.Message}");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error encolando actualización: {ex.Message}");
            }
        }

        private void UpdateCanvasUI()
        {
            try
            {
                canvas.Children.Clear();

                // Crear un grid para contener todos los elementos
                var grid = new Grid { Width = canvas.ActualWidth, Height = canvas.ActualHeight };

                // Limitar a máximo 5000 elementos por frame para evitar bloqueos
                int count = 0;
                int maxElements = Math.Min(cachedTriangles.Count, 5000);

                for (int i = 0; i < cachedTriangles.Count && count < maxElements; i++)
                {
                    var (p1, p2, p3, wireframe) = cachedTriangles[i];

                    if (wireframe)
                    {
                        DrawLineOnCanvas(p1, p2, Colors.White);
                        DrawLineOnCanvas(p2, p3, Colors.White);
                        DrawLineOnCanvas(p3, p1, Colors.White);
                        count += 3;
                    }
                    else
                    {
                        DrawTriangleOnCanvas(p1, p2, p3);
                        count += 1;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error en UpdateCanvasUI: {ex.Message}");
            }
        }

        private void DrawLineOnCanvas(Vector2 p1, Vector2 p2, Windows.UI.Color color)
        {
            try
            {
                var line = new Microsoft.UI.Xaml.Shapes.Line
                {
                    X1 = p1.X,
                    Y1 = p1.Y,
                    X2 = p2.X,
                    Y2 = p2.Y,
                    Stroke = new Microsoft.UI.Xaml.Media.SolidColorBrush(color),
                    StrokeThickness = 0.5
                };
                canvas.Children.Add(line);
            }
            catch { }
        }

        private void DrawTriangleOnCanvas(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            try
            {
                var polygon = new Microsoft.UI.Xaml.Shapes.Polygon
                {
                    Points = new Microsoft.UI.Xaml.Media.PointCollection
                    {
                        new Windows.Foundation.Point(p1.X, p1.Y),
                        new Windows.Foundation.Point(p2.X, p2.Y),
                        new Windows.Foundation.Point(p3.X, p3.Y)
                    },
                    Fill = new Microsoft.UI.Xaml.Media.SolidColorBrush(Colors.DarkGray),
                    Stroke = new Microsoft.UI.Xaml.Media.SolidColorBrush(Colors.LightGray),
                    StrokeThickness = 0.3
                };
                canvas.Children.Add(polygon);
            }
            catch { }
        }

        private bool IsOffscreen(Vector2 p1, Vector2 p2, Vector2 p3, double width, double height)
        {
            return (p1.X < 0 && p2.X < 0 && p3.X < 0) ||
                   (p1.X > width && p2.X > width && p3.X > width) ||
                   (p1.Y < 0 && p2.Y < 0 && p3.Y < 0) ||
                   (p1.Y > height && p2.Y > height && p3.Y > height);
        }

        private Matrix4x4 CreateWorldMatrix()
        {
            var trans = Matrix4x4.CreateTranslation(currentModel.Transform.Position.X, currentModel.Transform.Position.Y, currentModel.Transform.Position.Z);
            var rotX = Matrix4x4.CreateRotationX(currentModel.Transform.Rotation.X);
            var rotY = Matrix4x4.CreateRotationY(currentModel.Transform.Rotation.Y);
            var rotZ = Matrix4x4.CreateRotationZ(currentModel.Transform.Rotation.Z);
            var scale = Matrix4x4.CreateScale(currentModel.Transform.Scale.X, currentModel.Transform.Scale.Y, currentModel.Transform.Scale.Z);

            return scale * rotX * rotY * rotZ * trans;
        }

        private Matrix4x4 CreateViewMatrix()
        {
            var cameraPos = new Vec3(
                MathF.Cos(cameraRotationY) * MathF.Cos(cameraRotationX) * cameraDistance,
                MathF.Sin(cameraRotationX) * cameraDistance,
                MathF.Sin(cameraRotationY) * MathF.Cos(cameraRotationX) * cameraDistance
            );

            var centerPos = new Vec3(
                cameraTransform.Position.X,
                cameraTransform.Position.Y,
                cameraTransform.Position.Z
            );

            return Matrix4x4.CreateLookAt(centerPos + cameraPos, centerPos, Vec3.UnitY);
        }

        private Matrix4x4 CreateProjectionMatrix(double canvasWidth, double canvasHeight)
        {
            var aspect = (float)(canvasWidth / Math.Max(canvasHeight, 1));
            return Matrix4x4.CreatePerspectiveFieldOfView(
                (float)Math.PI / 4,
                aspect,
                0.1f,
                10000f
            );
        }

        private Vector2 Project(Vertex vertex, Matrix4x4 world, Matrix4x4 view, Matrix4x4 projection, double canvasWidth, double canvasHeight)
        {
            if (canvasWidth <= 0 || canvasHeight <= 0)
                return new Vector2(0, 0);

            var pos = new Vector4(vertex.X, vertex.Y, vertex.Z, 1.0f);

            var worldPos = Vector4.Transform(pos, world);
            var viewPos = Vector4.Transform(worldPos, view);
            var projPos = Vector4.Transform(viewPos, projection);

            if (projPos.W == 0) return new Vector2(0, 0);

            var x = (projPos.X / projPos.W + 1) * (float)canvasWidth / 2;
            var y = (1 - projPos.Y / projPos.W) * (float)canvasHeight / 2;

            return new Vector2(x, y);
        }

        private void DrawLine(Vector2 p1, Vector2 p2, Windows.UI.Color color)
        {
            // Este método ya no se usa
        }

        private void DrawTriangle(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            // Este método ya no se usa
        }

        private void SaveTransformState()
        {
            if (currentModel == null) return;

            undoStack.Push(new Models.Transform
            {
                Position = currentModel.Transform.Position,
                Rotation = currentModel.Transform.Rotation,
                Scale = currentModel.Transform.Scale
            });

            redoStack.Clear();
        }

        private Models.Vector3 CalculateCenter()
        {
            if (currentModel.Vertices.Count == 0)
                return new Models.Vector3(0, 0, 0);

            float sumX = 0, sumY = 0, sumZ = 0;
            foreach (var v in currentModel.Vertices)
            {
                sumX += v.X;
                sumY += v.Y;
                sumZ += v.Z;
            }

            return new Models.Vector3(
                sumX / currentModel.Vertices.Count,
                sumY / currentModel.Vertices.Count,
                sumZ / currentModel.Vertices.Count
            );
        }

        private float CalculateBounds()
        {
            if (currentModel.Vertices.Count == 0)
                return 1;

            float minX = currentModel.Vertices[0].X;
            float maxX = minX;
            float minY = currentModel.Vertices[0].Y;
            float maxY = minY;
            float minZ = currentModel.Vertices[0].Z;
            float maxZ = minZ;

            foreach (var v in currentModel.Vertices)
            {
                minX = Math.Min(minX, v.X);
                maxX = Math.Max(maxX, v.X);
                minY = Math.Min(minY, v.Y);
                maxY = Math.Max(maxY, v.Y);
                minZ = Math.Min(minZ, v.Z);
                maxZ = Math.Max(maxZ, v.Z);
            }

            var dx = maxX - minX;
            var dy = maxY - minY;
            var dz = maxZ - minZ;

            return Math.Max(Math.Max(dx, dy), dz) / 2;
        }

        public void Dispose()
        {
            try
            {
                renderCts?.Cancel();
                renderTask?.Wait(1000);
                renderCts?.Dispose();
            }
            catch { }
        }
    }
}
