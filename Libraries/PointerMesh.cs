// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;

namespace ChudPad.Libraries;

internal static class PointerMesh
{
    private static Mesh? sphere;
    internal static Mesh Sphere
    {
        get
        {
            if (sphere != null) return sphere;
            const int rows = 8, columns = 12;
            var vertices = new Vector3[(rows + 1) * (columns + 1)];
            var triangles = new int[rows * columns * 6];
            for (int row = 0; row <= rows; row++)
            for (int column = 0; column <= columns; column++)
            {
                float latitude = Mathf.PI * row / rows, longitude = 2 * Mathf.PI * column / columns;
                vertices[row * (columns + 1) + column] = new Vector3(Mathf.Sin(latitude) * Mathf.Cos(longitude), Mathf.Cos(latitude), Mathf.Sin(latitude) * Mathf.Sin(longitude)) * .5f;
            }
            int index = 0;
            for (int row = 0; row < rows; row++)
            for (int column = 0; column < columns; column++)
            {
                int a = row * (columns + 1) + column, b = a + columns + 1;
                triangles[index++] = a; triangles[index++] = a + 1; triangles[index++] = b;
                triangles[index++] = b; triangles[index++] = a + 1; triangles[index++] = b + 1;
            }
            sphere = new Mesh { name = "ChudPad Pointer Mesh", vertices = vertices, triangles = triangles };
            sphere.RecalculateNormals(); sphere.RecalculateBounds(); return sphere;
        }
    }
    internal static void Clear() { if (sphere != null) UnityEngine.Object.Destroy(sphere); sphere = null; }
}
