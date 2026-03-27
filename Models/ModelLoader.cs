using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Windows.Storage;
using Assimp;

namespace galia.Models
{
    public static class ModelLoader
    {
        private static readonly AssimpContext AssimpContext = new AssimpContext();

        public static async Task<Model3D?> LoadAsync(StorageFile file)
        {
            try
            {
                var fileExtension = Path.GetExtension(file.Name).ToLowerInvariant();

                var model = new Model3D
                {
                    Name = Path.GetFileNameWithoutExtension(file.Name),
                    FilePath = file.Path
                };

                switch (fileExtension)
                {
                    case ".obj":
                        await LoadObjAsync(file, model);
                        break;
                    case ".fbx":
                        await LoadFbxAsync(file, model);
                        break;
                    default:
                        throw new InvalidOperationException(
                            $"Formato no soportado: {fileExtension}. Use .obj o .fbx");
                }

                if (model.Vertices.Count == 0)
                {
                    throw new InvalidOperationException(
                        "El archivo no contiene geometria valida.");
                }

                return model;
            }
            catch (Exception)
            {
                throw;
            }
        }

        private static async Task LoadObjAsync(StorageFile file, Model3D model)
        {
            try
            {
                var lines = await FileIO.ReadLinesAsync(file);
                ParseObjContent(lines, model);
            }
            catch (System.Runtime.InteropServices.COMException ex)
            {
                throw new InvalidOperationException(
                    "Error al leer el archivo OBJ. Verifique codificacion UTF-8.", ex);
            }
        }

        private static async Task LoadFbxAsync(StorageFile file, Model3D model)
        {
            try
            {
                var filePath = file.Path;
                var scene = AssimpContext.ImportFile(filePath, PostProcessSteps.Triangulate | PostProcessSteps.GenerateNormals);

                if (scene == null || scene.MeshCount == 0)
                {
                    throw new InvalidOperationException("El archivo FBX no contiene mallas validas.");
                }

                ProcessScene(scene, model);

                await Task.CompletedTask;
            }
            catch (AssimpException ex)
            {
                throw new InvalidOperationException(
                    $"Error al cargar archivo FBX: {ex.Message}", ex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Error al procesar archivo FBX: {ex.Message}", ex);
            }
        }

        private static void ProcessScene(Scene scene, Model3D model)
        {
            foreach (var mesh in scene.Meshes)
            {
                int vertexOffset = model.Vertices.Count;

                foreach (var vertex in mesh.Vertices)
                {
                    model.Vertices.Add(new Vertex(vertex.X, vertex.Y, vertex.Z));
                }

                foreach (var face in mesh.Faces)
                {
                    if (face.IndexCount >= 3)
                    {
                        for (int i = 0; i < face.IndexCount - 2; i++)
                        {
                            if (face.Indices.Count > i + 2)
                            {
                                model.Triangles.Add(new Triangle(
                                    vertexOffset + face.Indices[0],
                                    vertexOffset + face.Indices[i + 1],
                                    vertexOffset + face.Indices[i + 2]
                                ));
                            }
                        }
                    }
                }
            }
        }

        private static void ParseObjContent(IEnumerable<string> lines, Model3D model)
        {
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0)
                    continue;

                switch (parts[0])
                {
                    case "v":
                        ParseVertex(parts, model);
                        break;

                    case "f":
                        ParseFace(parts, model);
                        break;

                    case "vn":
                    case "vt":
                    case "mtllib":
                    case "usemtl":
                    case "o":
                    case "g":
                    case "s":
                        continue;
                }
            }
        }

        private static void ParseVertex(string[] parts, Model3D model)
        {
            if (parts.Length >= 4)
            {
                if (float.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out var x) &&
                    float.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var y) &&
                    float.TryParse(parts[3], System.Globalization.CultureInfo.InvariantCulture, out var z))
                {
                    model.Vertices.Add(new Vertex(x, y, z));
                }
            }
        }

        private static void ParseFace(string[] parts, Model3D model)
        {
            if (parts.Length < 4)
                return;

            var indices = new List<int>();
            for (int i = 1; i < parts.Length; i++)
            {
                var components = parts[i].Split('/');
                if (int.TryParse(components[0], out var idx))
                {
                    var vertexIndex = idx - 1;
                    if (vertexIndex >= 0 && vertexIndex < model.Vertices.Count)
                    {
                        indices.Add(vertexIndex);
                    }
                }
            }

            if (indices.Count >= 3)
            {
                for (int i = 1; i < indices.Count - 1; i++)
                {
                    model.Triangles.Add(new Triangle(
                        indices[0],
                        indices[i],
                        indices[i + 1]
                    ));
                }
            }
        }

        public static async Task SaveAsync(Model3D model, StorageFile file)
        {
            try
            {
                var lines = new List<string>();
                lines.Add("# Archivo OBJ");
                lines.Add($"# Objeto: {model.Name}");
                lines.Add($"# Vertices: {model.Vertices.Count}");
                lines.Add($"# Triangulos: {model.Triangles.Count}");
                lines.Add("");

                foreach (var vertex in model.Vertices)
                {
                    lines.Add($"v {vertex.X:F6} {vertex.Y:F6} {vertex.Z:F6}");
                }

                lines.Add("");
                lines.Add("# Caras");
                foreach (var triangle in model.Triangles)
                {
                    var v1 = triangle.V1 + 1;
                    var v2 = triangle.V2 + 1;
                    var v3 = triangle.V3 + 1;
                    lines.Add($"f {v1} {v2} {v3}");
                }

                await FileIO.WriteLinesAsync(file, lines);
            }
            catch (Exception)
            {
                throw;
            }
        }
    }
}
