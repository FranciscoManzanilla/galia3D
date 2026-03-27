using System;
using System.Collections.Generic;

namespace galia.Models
{
    public class Model3D
    {
        public string? Name { get; set; }
        public string? FilePath { get; set; }
        public List<Vertex> Vertices { get; set; }
        public List<Triangle> Triangles { get; set; }
        public Transform Transform { get; set; }

        public Model3D()
        {
            Vertices = new List<Vertex>();
            Triangles = new List<Triangle>();
            Transform = new Transform();
        }

        public void Clear()
        {
            Vertices.Clear();
            Triangles.Clear();
            Transform.Reset();
        }
    }
}

