using galia.Models;
using System.Collections.Generic;

namespace galia.Utilities
{
    public static class ModelUtilities
    {
        public static void CenterModel(Model3D model)
        {
            if (model.Vertices.Count == 0)
                return;

            float minX = model.Vertices[0].X;
            float maxX = minX;
            float minY = model.Vertices[0].Y;
            float maxY = minY;
            float minZ = model.Vertices[0].Z;
            float maxZ = minZ;

            foreach (var vertex in model.Vertices)
            {
                minX = System.Math.Min(minX, vertex.X);
                maxX = System.Math.Max(maxX, vertex.X);
                minY = System.Math.Min(minY, vertex.Y);
                maxY = System.Math.Max(maxY, vertex.Y);
                minZ = System.Math.Min(minZ, vertex.Z);
                maxZ = System.Math.Max(maxZ, vertex.Z);
            }

            float centerX = (minX + maxX) / 2;
            float centerY = (minY + maxY) / 2;
            float centerZ = (minZ + maxZ) / 2;

            var centeredVertices = new List<Vertex>();
            foreach (var vertex in model.Vertices)
            {
                centeredVertices.Add(new Vertex(
                    vertex.X - centerX,
                    vertex.Y - centerY,
                    vertex.Z - centerZ
                ));
            }

            model.Vertices.Clear();
            model.Vertices.AddRange(centeredVertices);
        }

        public static void NormalizeScale(Model3D model, float targetSize = 10f)
        {
            if (model.Vertices.Count == 0)
                return;

            float minX = model.Vertices[0].X;
            float maxX = minX;
            float minY = model.Vertices[0].Y;
            float maxY = minY;
            float minZ = model.Vertices[0].Z;
            float maxZ = minZ;

            foreach (var vertex in model.Vertices)
            {
                minX = System.Math.Min(minX, vertex.X);
                maxX = System.Math.Max(maxX, vertex.X);
                minY = System.Math.Min(minY, vertex.Y);
                maxY = System.Math.Max(maxY, vertex.Y);
                minZ = System.Math.Min(minZ, vertex.Z);
                maxZ = System.Math.Max(maxZ, vertex.Z);
            }

            float maxDim = System.Math.Max(System.Math.Max(maxX - minX, maxY - minY), maxZ - minZ);
            float scale = maxDim > 0 ? targetSize / maxDim : 1f;

            var scaledVertices = new List<Vertex>();
            foreach (var vertex in model.Vertices)
            {
                scaledVertices.Add(new Vertex(
                    vertex.X * scale,
                    vertex.Y * scale,
                    vertex.Z * scale
                ));
            }

            model.Vertices.Clear();
            model.Vertices.AddRange(scaledVertices);
        }

        public static int GetTriangleCount(Model3D model)
        {
            return model.Triangles.Count;
        }

        public static int GetVertexCount(Model3D model)
        {
            return model.Vertices.Count;
        }
    }
}
